using System;
using System.Collections.Generic;
using System.Threading;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using XGamingRuntime;

namespace ModSaves;

/// <summary>
/// Xbox app copies: copies containers through the Xbox runtime, the way the game reads and writes
/// them. It runs once, inside the first call the game makes that names or lists a container (that
/// call brings the provider handle), before the call goes on, so the game's first look at the save
/// set already finds the copies. Other threads that reach a container call meanwhile wait.
///
/// The containers copied from are only listed, opened and read: each is opened by its exact name
/// with the renaming switched off for that one call, read, and closed in the same method. Writes go
/// only to <see cref="SaveSetNames.CopyTarget"/>, with the renaming left on, so a name without the
/// set's prefix cannot reach the runtime from the write path. There is no delete call here.
/// </summary>
internal sealed class XboxCopy : ISaveStore
{
    private static readonly object Gate = new();
    private static int finished;

    [ThreadStatic]
    private static bool inside;

    /// <summary>
    /// Whether this thread is in the copy. Read by name in test runs, to let the copy's own
    /// commits through while it holds back the game's.
    /// </summary>
    internal static bool Running => inside;

    private readonly XGameSaveProviderHandle provider;
    private readonly string saveSet;
    private readonly string sourceSet;
    private Dictionary<string, XGameSaveContainerInfo>? stored;

    private XboxCopy(XGameSaveProviderHandle provider, string saveSet, string sourceSet)
    {
        this.provider = provider;
        this.saveSet = saveSet;
        this.sourceSet = sourceSet;
    }

    /// <summary>Called at the top of every hooked container call. Never throws.</summary>
    internal static void BeforeGameCall(XGameSaveProviderHandle? provider)
    {
        CopyPlan? plan = Startup.Copy;
        if (plan == null || inside || provider == null || Volatile.Read(ref finished) != 0)
        {
            return;
        }
        lock (Gate)
        {
            if (finished != 0)
            {
                return;
            }
            inside = true;
            try
            {
                Startup.MakeCopy(() => new XboxCopy(provider, Startup.SaveSet, plan.SourceSet), plan);
            }
            catch (Exception e)
            {
                Startup.Logger.LogError($"Copying saves into \"{Startup.SaveSet}\" failed: {e}");
            }
            finally
            {
                inside = false;
                Volatile.Write(ref finished, 1);
            }
        }
    }

    /// <summary>Every container the runtime knows, by stored name. One listing, with nothing hidden.</summary>
    private Dictionary<string, XGameSaveContainerInfo> Stored()
    {
        if (stored != null)
        {
            return stored;
        }
        Il2CppReferenceArray<XGameSaveContainerInfo>? infos;
        int result;
        XboxSaves.RawListing = true;
        try
        {
            result = XboxLists.Containers(provider, out infos);
        }
        finally
        {
            XboxSaves.RawListing = false;
        }
        Check(result, "listing the containers");
        var found = new Dictionary<string, XGameSaveContainerInfo>(StringComparer.Ordinal);
        if (infos != null)
        {
            foreach (XGameSaveContainerInfo info in infos)
            {
                found[info.Name] = info;
            }
        }
        stored = found;
        return found;
    }

    public string? WhyListsMayBeShort() => XboxCloud.Doubt();

    public IReadOnlyCollection<string> SourceUnits() => Existing(name => SaveSetNames.CopySource(name, sourceSet));

    public IReadOnlyCollection<string> SetUnits() => Existing(name => SaveSetNames.CopyTarget(name, saveSet, sourceSet));

    /// <summary>
    /// The game's containers that exist under the given stored names. A container without blobs
    /// counts as not there: nothing to copy from it, and nothing in it that a copy could replace.
    /// </summary>
    private List<string> Existing(Func<string, string> storedName)
    {
        var names = new List<string>();
        foreach (string name in SaveSetNames.GameContainers)
        {
            if (Stored().TryGetValue(storedName(name), out XGameSaveContainerInfo? info) && info.BlobCount > 0)
            {
                names.Add(name);
            }
        }
        return names;
    }

    public SaveUnit Read(string name)
    {
        string from = SaveSetNames.CopySource(name, sourceSet);
        string display = Stored().TryGetValue(from, out XGameSaveContainerInfo? info) ? info.DisplayName ?? string.Empty : string.Empty;
        XGameSaveContainerHandle container = OpenForReading(from);
        try
        {
            Check(XboxLists.Blobs(container, out Il2CppReferenceArray<XGameSaveBlobInfo>? blobInfos), $"listing {from}");
            var blobs = new List<SaveBlob>();
            if (blobInfos == null || blobInfos.Length == 0)
            {
                return new SaveUnit(name, display, blobs);
            }
            Check(XboxLists.Read(container, blobInfos, out Il2CppReferenceArray<XGameSaveBlob>? read), $"reading {from}");
            if (read == null || read.Length != blobInfos.Length)
            {
                throw new InvalidOperationException($"reading {from}: {read?.Length ?? 0} of {blobInfos.Length} blobs came back");
            }
            foreach (XGameSaveBlob blob in read)
            {
                byte[] data = blob.Data == null ? Array.Empty<byte>() : (byte[])blob.Data;
                if (blob.Info == null || data.Length != blob.Info.Size)
                {
                    throw new InvalidOperationException($"reading {from}: a blob came back short");
                }
                blobs.Add(new SaveBlob(blob.Info.Name, data));
            }
            return new SaveUnit(name, display, blobs);
        }
        finally
        {
            SDK.XGameSaveCloseContainer(container);
        }
    }

    /// <summary>
    /// A handle on an existing container, by its exact stored name. The renaming is off for this one
    /// name on this thread and for this call only. The handle is used for reading and closed by Read.
    /// </summary>
    private XGameSaveContainerHandle OpenForReading(string storedName)
    {
        XGameSaveContainerHandle container;
        int result;
        XboxSaves.RawName = storedName;
        try
        {
            result = SDK.XGameSaveCreateContainer(provider, storedName, out container);
        }
        finally
        {
            XboxSaves.RawName = null;
        }
        Check(result, $"opening {storedName}");
        return container;
    }

    public void Write(SaveUnit unit)
    {
        string to = SaveSetNames.CopyTarget(unit.Name, saveSet, sourceSet);
        if (XboxSaves.RawName != null || XboxSaves.RawListing)
        {
            throw new InvalidOperationException("a write with the renaming off");
        }
        // The renaming is on: whatever name were passed here, the runtime gets one with the set's prefix.
        Check(SDK.XGameSaveCreateContainer(provider, to, out XGameSaveContainerHandle container), $"opening {to}");
        try
        {
            // Looked at again at the last moment: a container that holds anything, or that cannot be
            // looked into, is left as it is.
            Check(XboxLists.Blobs(container, out Il2CppReferenceArray<XGameSaveBlobInfo>? there), $"looking into {to}");
            if (there == null) // an empty container answers with an empty list
            {
                throw new InvalidOperationException($"looking into {to}: no list came back");
            }
            if (there.Length > 0)
            {
                throw new InvalidOperationException($"{to} already holds a save");
            }
            Check(SDK.XGameSaveCreateUpdate(container, unit.DisplayName, out XGameSaveUpdateHandle update), $"starting the write of {to}");
            try
            {
                foreach (SaveBlob blob in unit.Blobs)
                {
                    Check(SDK.XGameSaveSubmitBlobWrite(update, blob.Name, blob.Data), $"writing {blob.Name} of {to}");
                }
                // One update for the whole container: the runtime commits it whole or not at all.
                Check(SDK.XGameSaveSubmitUpdate(update), $"committing {to}");
            }
            finally
            {
                SDK.XGameSaveCloseUpdateHandle(update);
            }
        }
        finally
        {
            SDK.XGameSaveCloseContainer(container);
        }
    }

    private static void Check(int result, string what)
    {
        if (result < 0)
        {
            throw new InvalidOperationException($"{what}: the Xbox runtime answered 0x{result:X8}");
        }
    }
}
