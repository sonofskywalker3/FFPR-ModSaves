using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace ModSaves;

/// <summary>
/// Steam copies: the saves are the files directly in the save folder, and a save set is a subfolder
/// of it. The source folder is only listed and read. Every write is below the set's folder: a part
/// file first, then a move to the final name that fails when that name exists.
/// Free of game and BepInEx types. (Untested on Steam, like the rest of the Steam side.)
/// </summary>
public sealed class FolderSaves : ISaveStore
{
    /// <summary>The ending of a file that is still being written; never listed, never copied.</summary>
    public const string PartSuffix = ".modsaves-part";

    /// <summary>A file Steam itself puts into the folders it syncs: no save of the game's.</summary>
    private const string SteamCloudMarker = "steam_autocloud.vdf";

    private readonly string sourceFolder;
    private readonly string setFolder;

    /// <summary>
    /// Refuses a set folder that is the source folder, holds it, or is a link (a junction could lead
    /// back into the player's own saves).
    /// </summary>
    public FolderSaves(string sourceFolder, string setFolder)
    {
        this.sourceFolder = Full(sourceFolder);
        this.setFolder = Full(setFolder);
        if (
            (this.sourceFolder + Path.DirectorySeparatorChar).StartsWith(
                this.setFolder + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            throw new InvalidOperationException("the save set's folder is, or holds, the folder to copy from");
        }
        RefuseLink();
    }

    private void RefuseLink()
    {
        if (Directory.Exists(setFolder) && (File.GetAttributes(setFolder) & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidOperationException("the save set's folder is a link");
        }
    }

    /// <summary>Whether a folder is a link that ends at the other folder. Throws for one that cannot be followed.</summary>
    public static bool LeadsTo(string folder, string other) =>
        Directory.Exists(folder)
        && (File.GetAttributes(Full(folder)) & FileAttributes.ReparsePoint) != 0
        && string.Equals(FinalPath.Of(Full(folder)), FinalPath.Of(Full(other)), StringComparison.OrdinalIgnoreCase);

    private static string Full(string folder)
    {
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
    }

    public IReadOnlyCollection<string> SourceUnits() => Files(sourceFolder);

    public IReadOnlyCollection<string> SetUnits() => Files(setFolder);

    /// <summary>Files on this PC: what is listed is all there is.</summary>
    public string? WhyListsMayBeShort() => null;

    private static List<string> Files(string folder)
    {
        var names = new List<string>();
        if (!Directory.Exists(folder))
        {
            return names;
        }
        foreach (string path in Directory.GetFiles(folder))
        {
            string name = Path.GetFileName(path);
            if (
                !name.EndsWith(PartSuffix, StringComparison.OrdinalIgnoreCase)
                && !name.Equals(SteamCloudMarker, StringComparison.OrdinalIgnoreCase)
            )
            {
                names.Add(name);
            }
        }
        return names;
    }

    public SaveUnit Read(string name)
    {
        string path = Path.Combine(sourceFolder, Plain(name));
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        return new SaveUnit(name, name, new[] { new SaveBlob(name, bytes.ToArray()) });
    }

    public void Write(SaveUnit unit)
    {
        if (unit.Blobs.Count != 1)
        {
            throw new InvalidOperationException("a save file is one piece");
        }
        string final = Path.Combine(setFolder, Plain(unit.Name));
        // A name of its own each time, and made new or not at all: nothing that is there is written over.
        string part = $"{final}.{Guid.NewGuid():N}{PartSuffix}";
        Directory.CreateDirectory(setFolder);
        RefuseLink();
        try
        {
            using (var stream = new FileStream(part, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(unit.Blobs[0].Data);
            }
            // Fails when the final name exists: a save in the set is never replaced.
            File.Move(part, final, overwrite: false);
        }
        catch
        {
            File.Delete(part);
            throw;
        }
    }

    /// <summary>
    /// Deletes what a copy that was cut short left in the set's folder: the plugin's own part files, by the whole
    /// form of their names, and nothing else. Returns how many. A folder that is a link is left alone.
    /// </summary>
    public static int DeletePartFiles(string setFolder)
    {
        var folder = new DirectoryInfo(Full(setFolder));
        if (!folder.Exists || (folder.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            return 0;
        }
        int deleted = 0;
        foreach (FileInfo file in folder.GetFiles("*" + PartSuffix))
        {
            if (PartName.IsMatch(file.Name))
            {
                file.Delete();
                deleted++;
            }
        }
        return deleted;
    }

    private static readonly Regex PartName = new(@"^.+\.[0-9a-f]{32}" + Regex.Escape(PartSuffix) + "$");

    /// <summary>A file's own name, never a path: nothing outside the two folders can be named.</summary>
    private static string Plain(string name)
    {
        if (string.IsNullOrEmpty(name) || Path.GetFileName(name) != name || name.EndsWith(PartSuffix, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"\"{name}\" is not a save file's name");
        }
        return name;
    }
}
