using System;
using System.Linq;
using ModSaves;
using Xunit;

namespace ModSaves.Tests;

/// <summary>The setting's moves and what the player is told about a copy.</summary>
public class CopySettingTests
{
    private static string[] Units(string list) => list.Split(',', StringSplitOptions.RemoveEmptyEntries);

    private static CopyResult Result(CopyOutcome outcome, string copied = "", string occupied = "", string leftOut = "") =>
        new(outcome, Units(copied), Units(occupied), Units(leftOut).Select(name => new LeftOutUnit(name, "why")).ToArray());

    [Theory]
    // setting, save set, set from the command line, copy-from option: runs, source set, records Done
    [InlineData("Yes", "Mod", false, null, true, "", true)]
    [InlineData(" yes ", "Mod", false, null, true, "", true)]
    [InlineData("No", "Mod", false, null, false, "", false)]
    [InlineData("Done", "Mod", false, null, false, "", false)]
    [InlineData("Auto", "Mod", false, null, true, "", true, null, true)]
    [InlineData(" auto ", "Mod", false, null, true, "", true, null, true)]
    [InlineData(null, "Mod", false, null, false, "", false)]
    [InlineData("", "Mod", false, null, false, "", false)]
    [InlineData("Maybe", "Mod", false, null, false, "", false)]
    [InlineData("Auto", "", false, null, false, "", false)]
    [InlineData("Auto", "Check", true, null, false, "", false)]
    [InlineData("Auto", "Check", true, null, false, "", false, "Auto")]
    [InlineData("Auto", "CopyT", true, "Check", true, "Check", false)]
    [InlineData("No", "CopyT", true, "Check", true, "Check", false, "Auto", true)]
    [InlineData("Yes", "", false, null, false, "", false)]
    [InlineData("Yes", "Slot", false, null, false, "", false)]
    [InlineData("Yes", "Check", true, null, false, "", false)]
    [InlineData("No", "CopyT", true, "Check", true, "Check", false)]
    [InlineData("Yes", "CopyT", true, "Check", true, "Check", false)]
    [InlineData("Yes", "Check2", true, "Check", false, "", false)]
    [InlineData("Yes", "Check", true, "check", false, "", false)]
    [InlineData("Yes", "CopyT", true, "Slot", false, "", false)]
    [InlineData("Yes", "", true, "Check", false, "", false)]
    public void Decide_copies_own_saves_only_when_the_config_file_lets_it(
        string? setting,
        string saveSet,
        bool setFromCommandLine,
        string? copyFrom,
        bool runs,
        string sourceSet,
        bool recordsDone,
        string? copyRule = null,
        bool onlyIfUnused = false
    )
    {
        CopyPlan plan = CopySetting.Decide(setting, saveSet, setFromCommandLine, copyFrom, copyRule);

        Assert.Equal(runs, plan.Run);
        Assert.Equal(sourceSet, plan.SourceSet);
        Assert.Equal(recordsDone, plan.RecordDone);
        Assert.Equal(onlyIfUnused, plan.OnlyIfUnused);
    }

    [Theory]
    // outcome: the setting after the copy, and once the player has seen the message (null: as it is)
    [InlineData(CopyOutcome.Complete, "Done", "Done")]
    [InlineData(CopyOutcome.Incomplete, "Yes", "Yes")]
    [InlineData(CopyOutcome.SetInUse, null, "No")]
    [InlineData(CopyOutcome.NothingFound, null, null)]
    [InlineData(CopyOutcome.NoFilesYet, null, null)]
    [InlineData(CopyOutcome.CloudNotRead, null, null)]
    [InlineData(CopyOutcome.Failed, null, null)]
    public void The_offer_ends_only_with_the_copy_made_or_the_player_told(CopyOutcome outcome, string? after, string? told)
    {
        CopyPlan own = CopySetting.Decide("Auto", "Mod", false, null), test = CopySetting.Decide("Auto", "CopyT", true, "Check");

        Assert.Equal(after, CopySetting.After(own, Result(outcome), told: false));
        Assert.Equal(told, CopySetting.After(own, Result(outcome), told: true));
        Assert.Null(CopySetting.After(test, Result(outcome), told: true));
    }

    [Theory]
    // what came, what was taken, what was left out: the first line's text, and the names in the lines after it
    [InlineData("Slot1,Slot22,System", "", "", "copied your own saves")]
    [InlineData("Slot,System", "", "", "copied only your autosave, settings and bestiary")]
    [InlineData("Slot1", "Slot22,Slot7,Slot4,Slot3,Slot2,System,Slot", "", "modded list: File 1",
        "File 2-4, 7, Quick Save, Autosave with settings and bestiary")]
    [InlineData("", "Slot20", "", "copied none", "File 20")]
    [InlineData("Slot1", "Slot3", "Slot2,Slot", "modded list: File 1", "File 3", "File 2, achievement progress")]
    [InlineData("0a1b", "2c3d", "", "modded list: other files", "other files")]
    public void The_message_says_what_came_and_names_the_rest(
        string copied, string occupied, string leftOut, string first, params string[] named)
    {
        string[] lines = CopyMessage.Text(Result(CopyOutcome.Complete, copied, occupied, leftOut), 2)!.Split('\n');

        Assert.Contains(first, lines[0]);
        Assert.Equal(named, lines.Skip(1).Select(line => line[(line.IndexOf(": ", StringComparison.Ordinal) + 2)..]));
    }

    [Theory]
    [InlineData(CopyOutcome.NothingFound, false)]
    [InlineData(CopyOutcome.SetInUse, true)]
    [InlineData(CopyOutcome.CloudNotRead, true)]
    [InlineData(CopyOutcome.Failed, true)]
    public void A_copy_that_did_not_happen_is_told_and_no_saves_at_all_is_not(CopyOutcome outcome, bool said) =>
        Assert.All(Enumerable.Range(1, 12), language => Assert.Equal(said, CopyMessage.Text(Result(outcome), language) != null));

    [Theory] // the coded names were read off real Steam saves
    [InlineData("ookrbATYovG3tEOXIH4HqWnsv8TrUlRWzM8AlCmW2mk=", "Slot1", 1, false)] // slot1
    [InlineData("7nCxyzTwG31W3Zlg70mo751W8ETH1n+Km0dWOzRU84Y=", "System", 0, true)] // slot21, the autosave
    [InlineData("Rl18osV3e9kPX9SMWQj8mqShFpTUmu1lf6Mb=FVVfqk=", "Slot22", 0, false)] // slot22, the quick save
    [InlineData("2E4HxIyL+Mvaahk1GRNNOgKrO4vDSSm72kHLbVt71hg=", "System", 0, true)] // system_slot
    [InlineData("dp3fS2vqP7GDj8eF72YKqbT7FIAF=e7Shy2CsTITm2E=", "System", 0, true)] // PictureBook
    [InlineData("V=SfwyU31ksiHpTxO7Rg2aBJrA18kSKvtF4jvDB4hRE=", "System", 0, true)] // System
    public void Steams_coded_names_are_known(string coded, string unit, int number, bool byTheGame)
    {
        Assert.Equal(unit, SaveFileNames.Plain(coded));
        Assert.Equal(number, SaveFileNames.FileNumber(coded));
        Assert.Equal(byTheGame, SaveFileNames.IsWrittenByTheGame(coded));
    }
}
