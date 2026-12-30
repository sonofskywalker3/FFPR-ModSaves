using System;
using System.Runtime.CompilerServices;

namespace ModSaves;

/// <summary>
/// The first code of the plugin that runs, and the one try around all the rest. BepInEx goes on without a plugin that
/// throws, and modded play would then save into the player's own saves. .NET runs this as soon as anything of the
/// plugin's file is used, before the plugin's class is made: that class's base constructor reads the settings file and
/// throws when it cannot. So this names no type of the game's or of BepInEx's, which an update may have taken away:
/// those are first needed inside <see cref="KeepApart"/>.
/// </summary>
internal static class Guard
{
#pragma warning disable CA2255 // "for applications only": here being first is the whole point
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Start()
    {
        try
        {
            KeepApart();
        }
        catch (Exception e)
        {
            SafetyStop.CloseGame(e); // does not come back
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void KeepApart() => Startup.KeepSavesApart();
}
