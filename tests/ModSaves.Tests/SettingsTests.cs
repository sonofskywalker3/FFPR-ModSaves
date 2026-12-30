using System;
using System.IO;
using System.Linq;
using ModSaves;
using Xunit;

namespace ModSaves.Tests;

/// <summary>The settings file: what is understood, what is told, and what never stops the game.</summary>
public sealed class SettingsTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "modsaves-" + Guid.NewGuid().ToString("N"));

    private string File_ => Path.Combine(folder, "settings.cfg");

    public SettingsTests() => Directory.CreateDirectory(folder);

    public void Dispose()
    {
        if (File.Exists(File_))
        {
            File.SetAttributes(File_, FileAttributes.Normal);
        }
        Directory.Delete(folder, true);
    }

    private Settings Open(params string[] lines)
    {
        File.WriteAllLines(File_, lines);
        return new Settings(File_, "Mod");
    }

    [Theory]
    // the lines, then the number of the first one not understood (0: none) and whether BepInEx throws for it
    [InlineData("[Saves]|SaveSet = Mod|CopyOwnSaves = No", 0)]
    [InlineData("# x = [y]||[Saves]|SaveSet=Mod|  copyOwnSaves=", 5)]
    [InlineData("[Saves]|SaveSet =|CopyOwnSaves = auto", 0)]
    [InlineData("[Saves]|CopyOwnSaves = Maybe", 2)]
    [InlineData("[Saves]|CopyOwnSaves", 2)]
    [InlineData("[Saves]|SaveSet = Slot", 2)]
    [InlineData("[Saves]|SaveSet = My Mod", 2)]
    [InlineData("CopyOwnSaves = No|[Saves]", 1)]
    [InlineData("[saves]|CopyOwnSaves = No", 1)]
    [InlineData("[Saves]|CopyOwnSaves = No|CopyOwnSaves = Yes", 3)]
    [InlineData("[Saves]|CopyOwnSaves = No|CopyOwnSaves = No", 0)]
    [InlineData("[Saves] CopyOwnSaves = Yes", 1, true)]
    [InlineData("[Saves]|\"CopyOwnSaves\" = Yes", 2, true)]
    [InlineData("[ Saves ]|CopyOwnSaves = Yes", 1, true)]
    [InlineData("[Sa'ves]", 1)]
    public void A_line_that_says_nothing_is_found(string text, int line, bool stops = false)
    {
        SettingsFault? fault = SettingsText.Read(text.Split('|')).Faults.FirstOrDefault();

        Assert.Equal(line, fault?.Line ?? 0);
        Assert.Equal(stops, fault?.StopsBepInEx ?? false);
    }

    [Fact]
    public void A_line_not_understood_copies_nothing_and_is_left_as_written()
    {
        Settings settings = Open("CopyOwnSaves = No", "[Saves]", "SaveSet = Abc");

        Assert.Equal(1, settings.Fault!.Line);
        Assert.Equal("Abc", settings.SaveSet);
        Assert.False(CopySetting.Decide(settings.Copy, "Abc", false, null, fault: settings.Fault).Run);
        Assert.Equal(3, File.ReadAllLines(File_).Length);
    }

    [Fact]
    public void Of_two_save_sets_the_last_counts_and_the_player_is_told()
    {
        Settings settings = Open("[Saves]", "SaveSet = Abc", "SaveSet = Xyz");

        Assert.Equal(("Xyz", 3, 2), (settings.SaveSet, settings.Fault!.Line, settings.Fault.EarlierLine));
        Assert.Contains("2", SettingsMessage.NotUnderstood(2, settings.Fault, "Xyz", "a.cfg").Split('\n')[0]);
    }

    [Theory]
    // every kind of fault that does not end the start, above or below an empty name
    [InlineData("[Saves]|SaveSet =|My mod|CopyOwnSaves = No")]
    [InlineData("[Saves]|SaveSet = Abc|SaveSet =")]
    [InlineData("SaveSet = Abc|[Saves]|SaveSet =")]
    [InlineData("[Saves]|CopyOwnSaves = Maybe|SaveSet =")]
    [InlineData("[Saves]|SaveSet =|saveset = Abc")]
    [InlineData("[Saves]|SaveSet =|[Save]|SaveSet = Abc")]
    public void An_empty_name_in_a_file_with_a_fault_is_no_choice(string text)
    {
        Settings settings = Open(text.Split('|'));

        Assert.NotNull(settings.Fault);
        Assert.Equal("Mod", settings.SaveSet);
    }

    [Fact]
    public void An_empty_name_in_a_sound_file_is_the_players_choice()
    {
        Assert.Equal("", Open("[Saves]", "SaveSet =", "CopyOwnSaves = No").SaveSet);
    }

    [Fact]
    public void A_new_file_has_both_settings_and_a_change_keeps_the_other_lines()
    {
        var settings = new Settings(File_, "Mod", "## head", "");
        File.AppendAllLines(File_, new[] { "# mine" });

        Assert.True(settings.SetCopy("Done"));

        SettingsReading reading = SettingsText.Read(File.ReadAllLines(File_));
        Assert.Equal(("Mod", "Done", 0), (reading.SaveSet, reading.CopyOwnSaves, reading.Faults.Count));
        Assert.Equal("## head", File.ReadAllLines(File_).First());
        Assert.Equal("# mine", File.ReadAllLines(File_).Last());
        Assert.Single(Directory.GetFiles(folder));
    }

    [Fact]
    public void A_missing_setting_is_added_below_its_section()
    {
        Open("[Saves]", "SaveSet = Abc");

        SettingsReading reading = SettingsText.Read(File.ReadAllLines(File_));
        Assert.Equal(("Abc", "Auto", 0), (reading.SaveSet, reading.CopyOwnSaves, reading.Faults.Count));
    }

    [Fact]
    public void A_file_that_cannot_be_written_stops_nothing_and_says_so()
    {
        File.WriteAllLines(File_, new[] { "[Saves]", "SaveSet = Abc" });
        File.SetAttributes(File_, FileAttributes.ReadOnly);

        var settings = new Settings(File_, "Mod");

        Assert.Equal(("Abc", "Auto"), (settings.SaveSet, settings.Copy));
        Assert.NotNull(settings.Unwritable);
        Assert.False(settings.SetCopy("Yes"));
        Assert.Equal(2, File.ReadAllLines(File_).Length);
        Assert.Single(Directory.GetFiles(folder));
    }

    [Fact]
    public void A_file_with_nothing_to_write_may_be_read_only()
    {
        File.WriteAllLines(File_, new[] { "[Saves]", "SaveSet = Abc", "CopyOwnSaves = No" });
        File.SetAttributes(File_, FileAttributes.ReadOnly);

        Assert.Null(new Settings(File_, "Mod").Unwritable);
    }

    [Fact]
    public void A_file_that_cannot_be_read_or_that_BepInEx_throws_for_stops_with_its_cause()
    {
        Assert.Equal(StopCause.SettingsLine, Assert.Throws<StopException>(() => Open("[Saves] SaveSet = Abc")).Cause);
        using FileStream held = new(File_, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Assert.Equal(StopCause.SettingsUnreadable, Assert.Throws<StopException>(() => new Settings(File_, "Mod")).Cause);
    }

    [Fact]
    public void Every_message_names_what_the_player_needs()
    {
        var fault = new SettingsFault(7, "\"SaveSet\" = {0}", true);
        Exception[] causes =
        {
            new StopException(StopCause.SettingsUnreadable, "why"),
            new StopException(StopCause.SettingsLine, "", fault),
            new StopException(StopCause.LinkedFolder, "set-folder"),
            new MissingMethodException("why"),
        };
        string[][] named = { new[] { "a.cfg", "why" }, new[] { "a.cfg", "7", fault.Text }, new[] { "set-folder" }, new[] { "why", "a.log" } };
        for (int language = 0; language <= 12; language++)
        {
            for (int i = 0; i < causes.Length; i++)
            {
                string text = SafetyStopText.For(language, causes[i], "a.cfg", "a.dll", "a.log");
                Assert.All(named[i].Append("a.dll"), part => Assert.Contains(part, text));
            }
            foreach (SettingsFault told in new[] { fault, fault with { EarlierLine = 5 } })
            {
                string notice = SettingsMessage.NotUnderstood(language, told, "Abc", "a.cfg");
                Assert.All(new[] { "7", fault.Text, "Abc", "a.cfg" }, part => Assert.Contains(part, notice));
                Assert.Equal(told.EarlierLine != 0, notice.Contains('5'));
                Assert.InRange(notice.Split('\n').Length, 1, 4);
            }
            Assert.Contains("a.cfg", SettingsMessage.OwnSaves(language, "a.cfg"));
            Assert.Contains("a.cfg", SettingsMessage.Unwritable(language, "a.cfg"));
            Assert.Contains("a b", SettingsMessage.BadName(language, "a b", "Mod"));
        }
    }

    [Fact]
    public void A_set_folder_that_is_a_link_to_the_own_saves_is_known()
    {
        string own = Path.Combine(folder, "own"), other = Path.Combine(folder, "other");
        string set = Path.Combine(own, "Mod");
        Directory.CreateDirectory(own);
        Directory.CreateDirectory(other);
        Assert.False(FolderSaves.LeadsTo(set, own)); // not there yet
        Directory.CreateDirectory(set);
        Assert.False(FolderSaves.LeadsTo(set + "/", own + "/"));
        Directory.Delete(set);

        Junction(set, other);
        Assert.False(FolderSaves.LeadsTo(set, own)); // moved elsewhere on purpose
        Directory.Delete(set);
        Junction(set, own);
        Assert.True(FolderSaves.LeadsTo(set + "/", own + "/"));
        Directory.Delete(set);
    }

    /// <summary>A junction needs no rights, unlike a symbolic link; .NET has no call for one.</summary>
    private static void Junction(string link, string target)
    {
        using var made = System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"") { CreateNoWindow = true })!;
        made.WaitForExit();
        Assert.True(Directory.Exists(link));
    }
}
