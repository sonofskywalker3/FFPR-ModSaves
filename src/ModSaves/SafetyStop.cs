using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using BepInEx.Logging;

namespace ModSaves;

/// <summary>
/// The end of a start in which modded saves cannot be kept apart. The game would save into the player's own saves,
/// so it is closed while it still loads, before it has opened a save, and a Windows message says why and what to do.
/// A step that fails does not keep the next from happening, and nothing here needs the game, a patch or the plugin's
/// own log: those may be what has just failed.
/// </summary>
internal static class SafetyStop
{
    private const int RetryMs = 1000;

    internal static void CloseGame(Exception why)
    {
        Try(() => Log(why));
        string text = SafetyStopText.Plain;
        Try(() => text = Text(why));
        Try(() => WindowsBox.Stop(text));
        while (true) // the caller must never go on, not even while Windows ends the process
        {
            // Not Environment.Exit: it waits for others.
            Try(() => Process.GetCurrentProcess().Kill());
            Thread.Sleep(RetryMs);
        }
    }

    private static void Try(Action step)
    {
        try
        {
            step();
        }
        catch (Exception)
        {
            // The next step matters more, and there is nobody left to tell.
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string Text(Exception why) =>
        SafetyStopText.For(WindowsBox.Language(), why, GameFiles.Settings, GameFiles.Dll, GameFiles.Log);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Log(Exception why)
    {
        ManualLogSource log = Logger.CreateLogSource(Plugin.Name);
        log.LogFatal($"Modded saves cannot be kept apart from your own, so the game is closed: {why}");
        // The file is written every two seconds only, and the player may be faster.
        foreach (DiskLogListener disk in Logger.Listeners.OfType<DiskLogListener>())
        {
            disk.LogWriter?.Flush();
        }
    }
}
