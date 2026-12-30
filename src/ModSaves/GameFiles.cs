using System.IO;
using BepInEx;

namespace ModSaves;

/// <summary>The files a message names, as paths below the game's folder.</summary>
internal static class GameFiles
{
    internal static string SettingsPath => Path.Combine(Paths.ConfigPath, Plugin.Guid + ".cfg");

    internal static string Settings => Below(SettingsPath);

    internal static string Dll => Below(typeof(GameFiles).Assembly.Location);

    internal static string Log => Below(Path.Combine(Paths.BepInExRootPath, "LogOutput.log"));

    private static string Below(string path) => Path.GetRelativePath(Paths.GameRootPath, path);
}
