using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace ModSaves;

/// <summary>
/// What a unit of a save set holds, by the cloud containers' names: "Slot1" to "Slot20" a file of the save list,
/// "Slot22" the quick save, "System" the autosave, settings and bestiary, "Slot" the achievements' progress.
/// Steam keeps the same things in files with coded names, translated here. Free of game and BepInEx types.
/// </summary>
public static class SaveFileNames
{
    public const string System = "System", Achievements = "Slot", QuickSave = "Slot22";
    private const string FilePrefix = "Slot", Extension = ".sav";
    private const int SteamAutosave = 21, LastSteamSlot = 22;

    private static readonly Dictionary<string, string> steam = SteamNames();

    /// <summary>The container's name for a Steam file the game writes; any other name as it is.</summary>
    public static string Plain(string unit) => steam.TryGetValue(unit, out string? name) ? name : unit;

    /// <summary>
    /// Whether the game writes this unit without the player saving. A set with only such units has no save the
    /// player made. A name nobody knows counts as a save.
    /// </summary>
    public static bool IsWrittenByTheGame(string unit) => Plain(unit) is System or Achievements;

    /// <summary>The number in the save list, or 0 for everything else.</summary>
    public static int FileNumber(string unit)
    {
        string name = Plain(unit);
        return name != QuickSave
            && name.StartsWith(FilePrefix, StringComparison.Ordinal)
            && int.TryParse(name.AsSpan(FilePrefix.Length), out int n)
            ? n
            : 0;
    }

    /// <summary>
    /// The name Steam's copies give a file: the SHA-256 of its plain name in Base64, with "=" for "/"
    /// (FileOperationUtility.ConvertSha256, FF2 1.2.1.0; public save tools list the same names).
    /// </summary>
    internal static string SteamName(string plain) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(plain + Extension))).Replace('/', '=');

    private static Dictionary<string, string> SteamNames()
    {
        // without regard to case, like the file system
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 1; i <= LastSteamSlot; i++)
        {
            names[SteamName("slot" + i)] = i == SteamAutosave ? System : FilePrefix + i;
        }
        foreach (string plain in new[] { "System", "system_slot", "PictureBook" })
        {
            names[SteamName(plain)] = System;
        }
        return names;
    }
}
