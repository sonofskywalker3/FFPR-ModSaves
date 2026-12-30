using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ModSaves;
using Xunit;

namespace ModSaves.Tests;

public class SaveCopyTests
{
    /// <summary>Two sets of units in memory. Records every call, and can fail a read or a write by name.</summary>
    private sealed class FakeStore : ISaveStore
    {
        public readonly Dictionary<string, byte[]> Source = new();
        public readonly Dictionary<string, byte[]> Set = new();
        public readonly List<string> Calls = new();
        public string? FailRead;
        public string? FailWrite;
        public bool FailListing;
        public string? Doubt;

        public IReadOnlyCollection<string> SourceUnits()
        {
            if (FailListing)
            {
                throw new InvalidOperationException("listing");
            }
            return Source.Keys.ToList();
        }

        public IReadOnlyCollection<string> SetUnits() => Set.Keys.ToList();

        public string? WhyListsMayBeShort() => Doubt;

        public SaveUnit Read(string name)
        {
            Calls.Add("read " + name);
            if (FailRead?.Split(',').Contains(name) == true)
            {
                throw new InvalidOperationException("read");
            }
            byte[] data = Source[name];
            SaveBlob[] blobs = data.Length == 0 ? Array.Empty<SaveBlob>() : new[] { new SaveBlob(name + ".sav", data) };
            return new SaveUnit(name, name, blobs);
        }

        public void Write(SaveUnit unit)
        {
            Calls.Add("write " + unit.Name);
            if (unit.Name == FailWrite)
            {
                throw new InvalidOperationException("write");
            }
            Set.Add(unit.Name, unit.Blobs[0].Data);
        }
    }

    private static FakeStore Store(string source, string set)
    {
        var store = new FakeStore();
        foreach (string name in source.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            store.Source[name] = new byte[] { 1, (byte)name.Length };
        }
        foreach (string name in set.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            store.Set[name] = new byte[] { 9 };
        }
        return store;
    }

    [Theory]
    [InlineData("Slot1,Slot22,System", "", "Slot1,Slot22,System", "")]
    [InlineData("Slot1,Slot2,System", "Slot2,System", "Slot1", "Slot2,System")]
    [InlineData("Slot1", "slot1", "", "Slot1")]
    [InlineData("Slot1", "Slot1", "", "Slot1")]
    public void Copies_only_into_empty_places(string source, string set, string copied, string occupied)
    {
        FakeStore store = Store(source, set);
        var before = store.Set.ToDictionary(p => p.Key, p => p.Value);

        CopyResult result = SaveCopy.Run(store);

        Assert.Equal(CopyOutcome.Complete, result.Outcome);
        Assert.Equal(copied, string.Join(",", result.Copied));
        Assert.Equal(occupied, string.Join(",", result.Occupied));
        foreach (var kept in before)
        {
            Assert.Same(kept.Value, store.Set[kept.Key]);
        }
        foreach (string name in result.Copied)
        {
            Assert.Equal(store.Source[name], store.Set[name]);
        }
        Assert.DoesNotContain(store.Calls, call => result.Occupied.Any(name => call.EndsWith(" " + name)));
    }

    [Theory]
    [InlineData("", "Slot1,System", true)]
    [InlineData("System", "Slot1", true)] // the game's own first files are no save of the player's
    [InlineData("Slot,System", "Slot1", true)]
    [InlineData("Slot2", "", false)]
    [InlineData("Slot22,System", "", false)]
    [InlineData("0a1b", "", false)] // Steam: names nobody can read
    public void A_copy_nobody_asked_for_leaves_a_used_set_alone(string set, string copied, bool copies)
    {
        FakeStore store = Store("Slot1,System", set);
        int begun = 0;

        CopyResult result = SaveCopy.Run(store, onlyIfUnused: true, beforeWrites: () => begun++);

        Assert.Equal(copies ? CopyOutcome.Complete : CopyOutcome.SetInUse, result.Outcome);
        Assert.Equal(copied, string.Join(",", result.Copied));
        Assert.Equal(copies ? 1 : 0, begun);
        if (!copies)
        {
            Assert.Empty(store.Calls);
        }
    }

    [Fact]
    public void A_copy_nobody_asked_for_waits_for_files_that_have_not_arrived()
    {
        FakeStore store = Store("Slot,System", "");

        CopyResult early = SaveCopy.Run(store, onlyIfUnused: true, beforeWrites: () => Assert.Fail("Auto must stay"));
        CopyResult still = SaveCopy.Run(store, onlyIfUnused: true);
        store.Source["Slot1"] = new byte[] { 1 };
        CopyResult arrived = SaveCopy.Run(store, onlyIfUnused: true);

        Assert.Equal(CopyOutcome.NoFilesYet, early.Outcome);
        Assert.Equal(new[] { "Slot", "System" }, early.Copied);
        Assert.Equal(CopyOutcome.NothingFound, still.Outcome);
        Assert.Equal(CopyOutcome.Complete, arrived.Outcome);
        Assert.Equal(new[] { "Slot1" }, arrived.Copied);
    }

    [Fact]
    public void Nothing_is_written_when_the_start_of_the_copy_cannot_be_recorded()
    {
        FakeStore store = Store("Slot1,Slot2", "");

        CopyResult result = SaveCopy.Run(store, onlyIfUnused: true, beforeWrites: () => throw new IOException("read-only"));

        Assert.Equal(CopyOutcome.Failed, result.Outcome);
        Assert.Equal("read-only", result.Error);
        Assert.Empty(store.Set);
    }

    [Fact]
    public void A_second_run_copies_nothing()
    {
        FakeStore store = Store("Slot1,System", "");
        SaveCopy.Run(store);
        store.Calls.Clear();

        CopyResult again = SaveCopy.Run(store);

        Assert.Equal(CopyOutcome.Complete, again.Outcome);
        Assert.Empty(again.Copied);
        Assert.Empty(store.Calls);
    }

    [Fact]
    public void A_failed_listing_writes_nothing()
    {
        FakeStore store = Store("Slot1", "Slot9");
        store.FailListing = true;

        CopyResult result = SaveCopy.Run(store);

        Assert.Equal(CopyOutcome.Failed, result.Outcome);
        Assert.Empty(store.Calls);
    }

    [Theory]
    [InlineData("Slot2", null)]
    [InlineData(null, "Slot2")]
    public void A_unit_that_fails_is_left_out_by_name_and_the_next_run_brings_it(string? failRead, string? failWrite)
    {
        FakeStore store = Store("Slot1,Slot2,Slot3", "");
        store.FailRead = failRead;
        store.FailWrite = failWrite;

        CopyResult first = SaveCopy.Run(store);

        Assert.Equal(CopyOutcome.Incomplete, first.Outcome);
        Assert.Equal(new[] { "Slot1", "Slot3" }, first.Copied);
        Assert.Equal("Slot2", Assert.Single(first.LeftOut).Name);
        Assert.Equal(new[] { "Slot1", "Slot3" }, store.Set.Keys);

        store.FailRead = store.FailWrite = null;
        CopyResult second = SaveCopy.Run(store);

        Assert.Equal(CopyOutcome.Complete, second.Outcome);
        Assert.Equal(new[] { "Slot2" }, second.Copied);
    }

    [Theory]
    [InlineData("Slot1,System", true)]
    [InlineData("Slot1,System", false)]
    [InlineData("", true)] // the player's own may be there and not here
    public void Nothing_is_written_while_the_cloud_may_not_have_been_read(string source, bool onlyIfUnused)
    {
        FakeStore store = Store(source, "");
        store.Doubt = "offline";

        CopyResult result = SaveCopy.Run(store, onlyIfUnused, () => Assert.Fail("the setting must stay"));

        Assert.Equal(CopyOutcome.CloudNotRead, result.Outcome);
        Assert.Equal("offline", result.Error);
        Assert.Empty(store.Set);
    }

    [Theory]
    [InlineData(0, 3, 3, true)]
    [InlineData(null, 3, 3, false)] // the start was not seen
    [InlineData(unchecked((int)0x80830004), 3, 3, false)] // the player chose to go on without the cloud
    [InlineData(0, 1, 3, false)] // the internet came back after the sync
    [InlineData(0, 3, 2, false)]
    [InlineData(0, null, 3, false)]
    [InlineData(0, 3, null, false)]
    public void The_cloud_counts_as_read_only_when_every_sign_says_so(int? answer, int? then, int? now, bool read) =>
        Assert.Equal(read, CloudReading.Doubt(answer, then, now) == null);

    [Fact]
    public void No_saves_to_copy_is_not_finished()
    {
        FakeStore store = Store("", "Slot1");

        CopyResult result = SaveCopy.Run(store);

        Assert.Equal(CopyOutcome.NothingFound, result.Outcome);
        Assert.Empty(store.Calls);
    }

    [Fact]
    public void A_listed_unit_that_comes_back_empty_is_left_out()
    {
        FakeStore store = Store("Slot1", "");
        store.Source["Slot2"] = Array.Empty<byte>();

        CopyResult result = SaveCopy.Run(store);

        Assert.Equal(new[] { "Slot1" }, result.Copied);
        Assert.Equal("Slot2", Assert.Single(result.LeftOut).Name);
        Assert.DoesNotContain("write Slot2", store.Calls);
    }

    private sealed class TempFolder : IDisposable
    {
        public readonly string Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "modsaves-" + Guid.NewGuid().ToString("N"));

        public TempFolder() => Directory.CreateDirectory(Path);

        public string File(string relative, string text)
        {
            string path = System.IO.Path.Combine(Path, relative);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            System.IO.File.WriteAllText(path, text);
            return path;
        }

        public Dictionary<string, string> Snapshot()
        {
            return Directory
                .GetFiles(Path, "*", SearchOption.AllDirectories)
                .ToDictionary(p => System.IO.Path.GetRelativePath(Path, p).Replace('\\', '/'), System.IO.File.ReadAllText);
        }

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }

    [Fact]
    public void Folder_copy_adds_missing_files_to_the_set_and_changes_nothing_else()
    {
        using var saves = new TempFolder();
        saves.File("a.sav", "own a");
        saves.File("b.sav", "own b");
        saves.File("Other/a.sav", "another set");
        saves.File("Mod/b.sav", "modded b");
        saves.File("steam_autocloud.vdf", "Steam's own");
        saves.File("Mod/c.sav" + FolderSaves.PartSuffix, "cut off");
        Dictionary<string, string> before = saves.Snapshot();
        var store = new FolderSaves(saves.Path, Path.Combine(saves.Path, "Mod") + "/");

        CopyResult result = SaveCopy.Run(store);

        Assert.Equal(new[] { "a.sav" }, result.Copied);
        Assert.Equal(new[] { "b.sav" }, result.Occupied);
        Dictionary<string, string> after = saves.Snapshot();
        Assert.Equal("own a", after["Mod/a.sav"]);
        after.Remove("Mod/a.sav");
        Assert.Equal(before, after);
    }

    [Fact]
    public void Folder_copy_makes_the_set_folder_and_a_second_run_copies_nothing()
    {
        using var saves = new TempFolder();
        saves.File("a.sav", "own a");
        string set = Path.Combine(saves.Path, "Mod");

        CopyResult first = SaveCopy.Run(new FolderSaves(saves.Path, set));
        Dictionary<string, string> afterFirst = saves.Snapshot();
        CopyResult second = SaveCopy.Run(new FolderSaves(saves.Path, set));

        Assert.Equal(new[] { "a.sav" }, first.Copied);
        Assert.Empty(second.Copied);
        Assert.Equal(new[] { "a.sav" }, second.Occupied);
        Assert.Equal(afterFirst, saves.Snapshot());
        Assert.Equal(new[] { "Mod/a.sav", "a.sav" }, afterFirst.Keys.OrderBy(k => k, StringComparer.Ordinal));
    }

    [Fact]
    public void Folder_write_never_replaces_a_file_and_never_leaves_the_set_folder()
    {
        using var saves = new TempFolder();
        saves.File("a.sav", "own a");
        saves.File("Mod/a.sav", "modded a");
        var store = new FolderSaves(saves.Path, Path.Combine(saves.Path, "Mod"));
        Dictionary<string, string> before = saves.Snapshot();
        SaveUnit Unit(string name) => new(name, name, new[] { new SaveBlob(name, new byte[] { 1 }) });

        Assert.Throws<IOException>(() => store.Write(Unit("a.sav")));
        Assert.Throws<InvalidOperationException>(() => store.Write(Unit("../a.sav")));
        Assert.Throws<InvalidOperationException>(() => store.Write(Unit(Path.Combine(saves.Path, "a.sav"))));

        Assert.Equal(before, saves.Snapshot());
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("Mod", "")]
    [InlineData("Mod/Deeper", "Mod")]
    public void Folder_copy_refuses_a_set_folder_that_is_or_holds_the_source(string source, string set)
    {
        using var saves = new TempFolder();
        Directory.CreateDirectory(Path.Combine(saves.Path, "Mod", "Deeper"));

        Assert.Throws<InvalidOperationException>(
            () => new FolderSaves(Path.Combine(saves.Path, source), Path.Combine(saves.Path, set))
        );
    }

    [Fact]
    public void Only_the_plugins_own_unfinished_files_are_deleted()
    {
        using var saves = new TempFolder();
        string mark = new('a', 32);
        saves.File($"Mod/x=.{mark}{FolderSaves.PartSuffix}", "cut off");
        saves.File($"own.{mark}{FolderSaves.PartSuffix}", "not in the set's folder");
        saves.File($"Mod/Deeper/x.{mark}{FolderSaves.PartSuffix}", "below it");
        saves.File("Mod/x=", "a save");
        saves.File($"Mod/x{FolderSaves.PartSuffix}", "not the plugin's form");

        Assert.Equal(1, FolderSaves.DeletePartFiles(Path.Combine(saves.Path, "Mod")));
        Assert.Equal(0, FolderSaves.DeletePartFiles(Path.Combine(saves.Path, "None")));

        Assert.Equal(4, saves.Snapshot().Count);
        Assert.False(File.Exists(Path.Combine(saves.Path, "Mod", $"x=.{mark}{FolderSaves.PartSuffix}")));
    }
}
