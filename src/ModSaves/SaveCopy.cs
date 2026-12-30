using System;
using System.Collections.Generic;
using System.Linq;

namespace ModSaves;

/// <summary>One named piece of a save unit, byte for byte as stored (a blob of a cloud container, or a file).</summary>
public sealed record SaveBlob(string Name, byte[] Data);

/// <summary>
/// One thing the game saves as a whole, under the name the game gives it: a cloud-save container
/// ("Slot1", "System") on the Xbox app copies, a file of the save folder on Steam.
/// </summary>
public sealed record SaveUnit(string Name, string DisplayName, IReadOnlyList<SaveBlob> Blobs);

/// <summary>
/// Where saves are copied from and to. The source is the player's own saves (or another save set in
/// a test): an implementation may only read it. The only thing it may change is the save set, and
/// there only by adding a unit that is not there yet, whole or not at all.
/// </summary>
public interface ISaveStore
{
    /// <summary>The units that exist in the source, by the game's names.</summary>
    IReadOnlyCollection<string> SourceUnits();

    /// <summary>The units that exist in the save set, by the game's names.</summary>
    IReadOnlyCollection<string> SetUnits();

    /// <summary>
    /// Why the two lists may be short of saves that exist elsewhere (a cloud that was not read), or null when
    /// they are known to be whole. Asked right before the first write.
    /// </summary>
    string? WhyListsMayBeShort();

    /// <summary>A unit of the source. Reads only.</summary>
    SaveUnit Read(string name);

    /// <summary>Adds a unit to the save set, whole or not at all. Throws when it cannot, or when the place is taken.</summary>
    void Write(SaveUnit unit);
}

public enum CopyOutcome
{
    /// <summary>Every save of the source is in the set, or its place there was taken; nothing is owed.</summary>
    Complete,

    /// <summary>Some units could not be read or written (<see cref="CopyResult.LeftOut"/>); the others were copied.</summary>
    Incomplete,

    /// <summary>
    /// There is no save of the player's to copy, and nothing was written. Not counted as finished: saves that a
    /// cloud sync has not brought yet look the same.
    /// </summary>
    NothingFound,

    /// <summary>
    /// The copy was to be made by itself, for a save set nobody has used, and there are saves in the set:
    /// nothing was read or written.
    /// </summary>
    SetInUse,

    /// <summary>
    /// Only what the game writes on its own was found (settings, autosave), and that was copied. The player's
    /// files may still come, so it looks again at the next start.
    /// </summary>
    NoFilesYet,

    /// <summary>The lists may be short of saves in the cloud (<see cref="CopyResult.Error"/> says why): nothing was written.</summary>
    CloudNotRead,

    /// <summary>The saves could not be listed, or the start of the copy not be written down: nothing was written.</summary>
    Failed,
}

/// <summary>A unit that was not copied, and why.</summary>
public sealed record LeftOutUnit(string Name, string Reason);

/// <summary>What a copy did. <see cref="Occupied"/> are the places that were taken and left as they were.</summary>
public sealed record CopyResult(
    CopyOutcome Outcome,
    IReadOnlyList<string> Copied,
    IReadOnlyList<string> Occupied,
    IReadOnlyList<LeftOutUnit> LeftOut,
    string? Error = null
);

/// <summary>
/// Copies the source's saves into the save set's empty places. Free of game and BepInEx types.
///
/// A place that is taken is never written. A unit that cannot be read or written is left out and named, and the
/// others are copied. Running it again copies only what is still missing.
/// </summary>
public static class SaveCopy
{
    /// <param name="onlyIfUnused">Copy nothing when the set holds a save already (the copy nobody asked for).</param>
    /// <param name="beforeWrites">
    /// Called once, when a save of the player's is about to be written. If it throws, nothing is written.
    /// </param>
    public static CopyResult Run(ISaveStore store, bool onlyIfUnused = false, Action? beforeWrites = null)
    {
        var copied = new List<string>();
        var occupied = new List<string>();
        var leftOut = new List<LeftOutUnit>();
        CopyResult Ended(CopyOutcome outcome, string? error = null) => new(outcome, copied, occupied, leftOut, error);

        var units = new List<SaveUnit>();
        bool hasFiles;
        try
        {
            // Without regard to case: on Steam these are file names.
            var taken = new HashSet<string>(store.SetUnits(), StringComparer.OrdinalIgnoreCase);
            List<string> names = store.SourceUnits().OrderBy(name => name, StringComparer.Ordinal).ToList();
            hasFiles = !names.All(SaveFileNames.IsWrittenByTheGame);
            if (onlyIfUnused && !taken.All(SaveFileNames.IsWrittenByTheGame))
            {
                return Ended(hasFiles ? CopyOutcome.SetInUse : CopyOutcome.NothingFound);
            }
            if (!hasFiles && names.All(taken.Contains))
            {
                string? doubt = store.WhyListsMayBeShort(); // the player's saves may be in the cloud
                return Ended(doubt == null ? CopyOutcome.NothingFound : CopyOutcome.CloudNotRead, doubt);
            }
            foreach (string name in names)
            {
                if (!taken.Add(name))
                {
                    occupied.Add(name);
                }
                else if (Try(name, leftOut, () => ReadWhole(store, name)) is { } unit)
                {
                    units.Add(unit);
                }
            }
            if (store.WhyListsMayBeShort() is { } why)
            {
                return Ended(CopyOutcome.CloudNotRead, why);
            }
            if (units.Count > 0 && hasFiles) // the game's own files alone do not make the set a used one
            {
                beforeWrites?.Invoke();
            }
        }
        catch (Exception e)
        {
            return Ended(CopyOutcome.Failed, e.Message);
        }
        foreach (SaveUnit unit in units)
        {
            if (Try(unit.Name, leftOut, () => { store.Write(unit); return unit; }) != null)
            {
                copied.Add(unit.Name);
            }
        }
        return Ended(leftOut.Count > 0 ? CopyOutcome.Incomplete : hasFiles ? CopyOutcome.Complete : CopyOutcome.NoFilesYet);
    }

    /// <summary>A listed unit holds something, so one that comes back with nothing was not read.</summary>
    private static SaveUnit ReadWhole(ISaveStore store, string name)
    {
        SaveUnit unit = store.Read(name);
        return unit.Blobs.Count > 0 ? unit : throw new InvalidOperationException("it came back empty");
    }

    private static SaveUnit? Try(string name, List<LeftOutUnit> leftOut, Func<SaveUnit> step)
    {
        try
        {
            return step();
        }
        catch (Exception e)
        {
            leftOut.Add(new LeftOutUnit(name, e.Message));
            return null;
        }
    }
}
