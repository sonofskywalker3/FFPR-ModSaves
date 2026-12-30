using System;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using Last.Management.XBox;
using XGamingRuntime;

namespace ModSaves;

/// <summary>
/// Xbox app copies: watches the start of the save provider, where the runtime syncs the saves with the cloud, for
/// <see cref="CloudReading"/>. Installed only for a start that copies. Whatever fails here leaves the copy unmade.
/// </summary>
internal static class XboxCloud
{
    private static int? providerAnswer;
    private static int? internetThen;

    internal static void Watch(Harmony harmony)
    {
        try
        {
            // The game's own answer to the start: a method the compiler named, so it is known by what it takes.
            MethodInfo? started = AccessTools.GetDeclaredMethods(typeof(XBoxSaveManager)).Find(IsStartCallback);
            Startup.RequireNative(started);
            harmony.Patch(started, prefix: new HarmonyMethod(typeof(XboxCloud), nameof(ProviderStarted)));
        }
        catch (Exception e)
        {
            Startup.Logger.LogError($"The start of the Xbox save provider cannot be watched, so no saves will be copied: {e}");
        }
    }

    private static bool IsStartCallback(MethodInfo method) =>
        method.GetParameters() is { Length: 2 } taken
        && taken[0].ParameterType == typeof(int)
        && taken[1].ParameterType == typeof(XGameSaveProviderHandle);

    private static void ProviderStarted(int __0)
    {
        providerAnswer = __0;
        internetThen = InternetLevel();
        Startup.Logger.LogInfo($"The Xbox save provider started: 0x{__0:X8}, Windows' internet level {internetThen}.");
    }

    internal static string? Doubt() => CloudReading.Doubt(providerAnswer, internetThen, InternetLevel());

    private static int? InternetLevel()
    {
        try
        {
            return GetNetworkConnectivityHint(out ConnectivityHint hint) == 0 ? hint.Level : null;
        }
        catch (EntryPointNotFoundException) // Windows 10 before 2004
        {
            return null;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ConnectivityHint
    {
        internal int Level;
        internal int Cost;
        internal byte ApproachingDataLimit;
        internal byte OverDataLimit;
        internal byte Roaming;
    }

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint GetNetworkConnectivityHint(out ConnectivityHint hint);
}
