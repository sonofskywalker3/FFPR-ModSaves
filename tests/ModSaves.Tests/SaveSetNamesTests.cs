using System;
using ModSaves;
using Xunit;

namespace ModSaves.Tests;

public class SaveSetNamesTests
{
    [Theory]
    [InlineData("C:/Saves/Steam/1/", "Mod", "C:/Saves/Steam/1/Mod/")]
    [InlineData("C:/Saves/Steam/1", "Mod", "C:/Saves/Steam/1/Mod/")]
    [InlineData("C:\\Saves\\Steam\\1\\", "Mod", "C:\\Saves\\Steam\\1\\Mod/")]
    [InlineData("C:/Saves/Steam/1/", "", "C:/Saves/Steam/1/")]
    public void SteamPath_adds_the_save_set_folder(string gamePath, string saveSet, string expected)
    {
        Assert.Equal(expected, SaveSetNames.SteamPath(gamePath, saveSet));
    }

    [Theory]
    [InlineData("Slot1", "Mod", "ModSlot1")]
    [InlineData("System", "Mod", "ModSystem")]
    [InlineData("ModSlot1", "Mod", "ModSlot1")]
    [InlineData("Slot1", "", "Slot1")]
    [InlineData("", "Mod", "Mod")]
    public void ToStored_prefixes_container_names_once(string name, string saveSet, string expected)
    {
        Assert.Equal(expected, SaveSetNames.ToStored(name, saveSet));
    }

    [Theory]
    [InlineData(new[] { "game.exe" }, null)]
    [InlineData(new[] { "game.exe", "-modsaves-saveset", "Test" }, "Test")]
    [InlineData(new[] { "game.exe", "-MODSAVES-SAVESET=Gallery" }, "Gallery")]
    [InlineData(new[] { "game.exe", "-modsaves-saveset" }, null)]
    [InlineData(new[] { "game.exe", "-modsaves-saveset=" }, null)]
    [InlineData(new[] { "game.exe", "-modsaves-saveset", "-batchmode" }, null)]
    public void FromCommandLine_reads_the_option(string[] args, string? expected)
    {
        Assert.Equal(expected, SaveSetNames.FromCommandLine(args));
    }

    [Theory]
    [InlineData("Mod", true)]
    [InlineData("Test2", true)]
    [InlineData("", true)]
    [InlineData("S", false)]
    [InlineData("Slot", false)]
    [InlineData("Sys", false)]
    [InlineData("My Set", false)]
    [InlineData("Modé", false)]
    public void Problem_refuses_names_that_overlap_the_game_containers(string saveSet, bool usable)
    {
        Assert.Equal(usable, SaveSetNames.Problem(saveSet) == null);
    }

    [Theory]
    [InlineData(new[] { "game.exe", "-modsaves-copyfrom", "Check" }, "Check")]
    [InlineData(new[] { "game.exe", "-modsaves-saveset", "CopyT", "-modsaves-copyfrom=Check" }, "Check")]
    [InlineData(new[] { "game.exe", "-modsaves-saveset", "CopyT" }, null)]
    public void OptionValue_reads_any_option_by_the_same_rules(string[] args, string? expected)
    {
        Assert.Equal(expected, SaveSetNames.OptionValue(args, CopySetting.CommandLineOption));
    }

    [Theory]
    [InlineData("Slot1", "Mod", "", "ModSlot1")]
    [InlineData("System", "Mod", "", "ModSystem")]
    [InlineData("Slot22", "CopyT", "Check", "CopyTSlot22")]
    public void CopyTarget_is_the_set_name_and_the_game_name(string gameName, string saveSet, string sourceSet, string expected)
    {
        Assert.Equal(expected, SaveSetNames.CopyTarget(gameName, saveSet, sourceSet));
        Assert.Equal(sourceSet + gameName, SaveSetNames.CopySource(gameName, sourceSet));
    }

    [Theory]
    // no set, a set the plugin refuses, a name the game does not use, a name already prefixed, the source itself
    [InlineData("Slot1", "", "")]
    [InlineData("Slot1", "Slot", "")]
    [InlineData("Slot1", "S", "")]
    [InlineData("Slot1", "My Set", "")]
    [InlineData("Slot21", "Mod", "")]
    [InlineData("slot1", "Mod", "")]
    [InlineData("ModSlot1", "Mod", "")]
    [InlineData("../Slot1", "Mod", "")]
    [InlineData("Slot1", "Mod", "Mod")]
    public void CopyTarget_refuses_anything_that_is_not_the_sets_own_container(string gameName, string saveSet, string sourceSet)
    {
        Assert.Throws<InvalidOperationException>(() => SaveSetNames.CopyTarget(gameName, saveSet, sourceSet));
    }

    [Fact]
    public void CopyTarget_is_never_one_of_the_games_own_containers()
    {
        string[] sets = { "Mod", "Slot21", "Slot3x", "System1", "Check", "A", "0" };
        foreach (string set in sets)
        {
            Assert.Null(SaveSetNames.Problem(set));
            foreach (string name in SaveSetNames.GameContainers)
            {
                Assert.DoesNotContain(SaveSetNames.CopyTarget(name, set, ""), SaveSetNames.GameContainers);
            }
        }
    }

    [Theory]
    [InlineData("ModSlot1", "Mod", true, "Slot1")]
    [InlineData("Slot1", "Mod", false, "Slot1")]
    [InlineData("RandoSlot1", "Mod", false, "RandoSlot1")]
    [InlineData("Slot1", "", false, "Slot1")]
    public void Stored_names_map_back_only_within_the_set(string stored, string saveSet, bool inSet, string gameName)
    {
        Assert.Equal(inSet, SaveSetNames.IsInSet(stored, saveSet));
        Assert.Equal(gameName, SaveSetNames.ToGame(stored, saveSet));
    }
}
