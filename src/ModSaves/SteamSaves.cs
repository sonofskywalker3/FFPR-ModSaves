using System;
using HarmonyLib;
using Last.Management;

namespace ModSaves;

/// <summary>
/// Steam copies: every save file is read and written under the folder SaveSlotManager.GetSavePath
/// returns, so adding the save set's subfolder there moves all of them. (Untested on Steam so
/// far: the method follows Silvris's FFPR-SaveIsolation showcase. On the Xbox app copies the game
/// never calls it.)
/// </summary>
[HarmonyPatch(typeof(SaveSlotManager), nameof(SaveSlotManager.GetSavePath))]
internal static class SteamSaves
{
    private static string? lastLogged;
    private static readonly object Gate = new();
    private static bool prepared;

    private static void Postfix(ref string __result)
    {
        string original = __result;
        __result = SaveSetNames.SteamPath(original, Startup.SaveSet);
        try
        {
            if (original != lastLogged)
            {
                Startup.Logger.LogInfo($"Save folder: {original} -> {__result}");
                lastLogged = original;
            }
            PrepareOnce(original, __result);
        }
        catch (Exception e)
        {
            // The game has its answer already, and it is the save set's folder.
            Startup.Logger.LogError($"The save set's folder could not be prepared: {e}");
        }
    }

    /// <summary>
    /// The first time the game asks for its save folder, before it gets the answer: a set folder that leads back to the
    /// own saves closes the game, what a copy that was cut short left in the set's folder goes, and the files of the
    /// folder to copy from go into it, where no file of that name is there yet. Never on an Xbox app copy (those copy
    /// containers, see XboxCopy).
    /// </summary>
    private static void PrepareOnce(string ownFolder, string setFolder)
    {
        if (!Startup.CopyFolders || string.IsNullOrEmpty(ownFolder))
        {
            return;
        }
        // another thread that asks meanwhile waits: its first look at the set finds the copies too
        lock (Gate)
        {
            if (prepared)
            {
                return;
            }
            prepared = true;
            StopAtLink(ownFolder, setFolder);
            CleanUp(setFolder);
            if (Startup.Copy is { } plan)
            {
                Startup.MakeCopy(() => new FolderSaves(SaveSetNames.SteamPath(ownFolder, plan.SourceSet), setFolder), plan);
            }
        }
    }

    private static void StopAtLink(string ownFolder, string setFolder)
    {
        bool same;
        try
        {
            same = FolderSaves.LeadsTo(setFolder, ownFolder);
        }
        catch (Exception e)
        {
            // A link that cannot be followed may lead anywhere.
            SafetyStop.CloseGame(e);
            return;
        }
        if (same)
        {
            SafetyStop.CloseGame(new StopException(StopCause.LinkedFolder, setFolder));
        }
    }

    private static void CleanUp(string setFolder)
    {
        try
        {
            int deleted = FolderSaves.DeletePartFiles(setFolder);
            if (deleted > 0)
            {
                Startup.Logger.LogInfo($"Deleted {deleted} unfinished file(s) of a copy that was cut short.");
            }
        }
        catch (Exception e)
        {
            Startup.Logger.LogWarning($"Unfinished files of an earlier copy could not be deleted: {e.Message}");
        }
    }
}
