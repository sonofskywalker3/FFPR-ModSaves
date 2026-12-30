using System;
using System.Collections.Generic;

namespace ModSaves;

/// <summary>A line of the settings file that says nothing the plugin knows.</summary>
/// <param name="StopsBepInEx">BepInEx throws for it, and then does not load the plugin at all.</param>
/// <param name="EarlierLine">The line that gives the same setting another value; 0 when that is not what is wrong.</param>
public sealed record SettingsFault(int Line, string Text, bool StopsBepInEx, int EarlierLine = 0);

/// <summary>What the file says; null for a setting it does not have (or not where it belongs).</summary>
public sealed record SettingsReading(string? SaveSet, string? CopyOwnSaves, IReadOnlyList<SettingsFault> Faults);

/// <summary>
/// The settings file's lines, read by BepInEx's rules (ConfigFile.Reload, ConfigDefinition) and written in its form.
/// BepInEx itself passes over a line it has no use for, and the player who wrote it would never know. Free of game and
/// BepInEx types.
/// </summary>
public static class SettingsText
{
    public const string SaveSet = "SaveSet", CopyOwnSaves = "CopyOwnSaves";

    private const string Section = "Saves";
    private const string RefusedInNames = "=\n\t\\\"'[]";

    private static readonly Dictionary<string, string[]> about = new()
    {
        [SaveSet] = new[]
        {
            "## Name of the separate save set (letters and digits). Steam: a subfolder of the save folder. Xbox "
                + "app: a prefix on every cloud-save container. Use a different name per mod setup to keep "
                + "several sets apart. Leave empty to use the normal saves. The command-line option "
                + "-modsaves-saveset <name> overrides it for one start.",
            "# Setting type: String",
            "# Default value: Mod",
        },
        [CopyOwnSaves] = new[]
        {
            "## Auto: copy your own saves into the separate save set (all files, quick save, autosave, settings and "
                + "bestiary) at the first start, if the set has no saves yet. Yes: copy them at the next start, "
                + "into the places that are still empty in the set. No: do not copy. Your own saves are only read, "
                + "and a save already in the set is never replaced. The plugin sets this to Done when all are "
                + "copied, and to No when Auto finds saves in the set. After No, write Yes here to have the copy made; "
                + "after Done too, if you want places filled that are empty now.",
            "# Setting type: String",
            "# Default value: Auto",
        },
    };

    public static SettingsReading Read(IReadOnlyList<string> lines)
    {
        var faults = new List<SettingsFault>();
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var lineOf = new Dictionary<string, int>(StringComparer.Ordinal);
        string section = string.Empty;
        int sectionFault = -1; // where the present section's own fault is in the list
        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }
            if (IsSection(line, out string name))
            {
                section = name;
                sectionFault = section == Section ? -1 : faults.Count;
                if (sectionFault >= 0)
                {
                    faults.Add(new SettingsFault(i + 1, line, false));
                }
                continue;
            }
            if (!IsSetting(line, out string key, out string value))
            {
                faults.Add(new SettingsFault(i + 1, line, false));
                continue;
            }
            if (sectionFault >= 0 && Refused(section))
            {
                // BepInEx throws at the first setting below such a line; the line above is the one to mend
                faults[sectionFault] = faults[sectionFault] with { StopsBepInEx = true };
            }
            if (Refused(key))
            {
                faults.Add(new SettingsFault(i + 1, line, true));
            }
            else if (section != Section || !Known(key, value))
            {
                faults.Add(new SettingsFault(i + 1, line, false));
            }
            else
            {
                if (values.TryGetValue(key, out string? before) && before != value)
                {
                    faults.Add(new SettingsFault(i + 1, line, false, lineOf[key]));
                }
                values[key] = value; // the last one counts, as in BepInEx
                lineOf[key] = i + 1;
            }
        }
        return new SettingsReading(values.GetValueOrDefault(SaveSet), values.GetValueOrDefault(CopyOwnSaves), faults);
    }

    /// <summary>The same lines with one setting changed, or added with its description. All other lines stay.</summary>
    public static List<string> With(IReadOnlyList<string> lines, string key, string value)
    {
        var changed = new List<string>(lines);
        string section = string.Empty;
        int end = -1; // after the last line of [Saves] that says something
        bool found = false;
        for (int i = 0; i < changed.Count; i++)
        {
            string line = changed[i].Trim();
            if (IsSection(line, out string name))
            {
                section = name;
            }
            else if (section == Section && !line.StartsWith('#') && IsSetting(line, out string there, out _) && there == key)
            {
                changed[i] = $"{key} = {value}";
                found = true;
            }
            if (section == Section && line.Length > 0)
            {
                end = i + 1;
            }
        }
        if (found)
        {
            return changed;
        }
        if (end < 0)
        {
            changed.Add($"[{Section}]");
            end = changed.Count;
        }
        var added = new List<string> { string.Empty };
        added.AddRange(about[key]);
        added.Add($"{key} = {value}");
        changed.InsertRange(end, added);
        return changed;
    }

    private static bool IsSection(string line, out string name)
    {
        bool section = line.Length > 1 && line.StartsWith('[') && line.EndsWith(']');
        name = section ? line[1..^1] : string.Empty;
        return section;
    }

    private static bool IsSetting(string line, out string key, out string value)
    {
        int equals = line.IndexOf('=');
        key = equals < 0 ? string.Empty : line[..equals].Trim();
        value = equals < 0 ? string.Empty : line[(equals + 1)..].Trim();
        return equals >= 0;
    }

    private static bool Refused(string name) => name != name.Trim() || name.IndexOfAny(RefusedInNames.ToCharArray()) >= 0;

    private static bool Known(string key, string value) =>
        key switch
        {
            SaveSet => SaveSetNames.Problem(value) == null,
            CopyOwnSaves => CopySetting.IsKnown(value),
            _ => false,
        };
}
