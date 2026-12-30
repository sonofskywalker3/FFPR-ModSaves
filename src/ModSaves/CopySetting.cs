using System;

namespace ModSaves;

/// <summary>Whether this start copies, and from where.</summary>
/// <param name="OnlyIfUnused">The copy made without being asked for: only into a save set without saves.</param>
public sealed record CopyPlan(bool Run, string SourceSet, bool RecordDone, string Reason, bool OnlyIfUnused = false);

/// <summary>The CopyOwnSaves setting and the test option that copies from another save set.</summary>
public static class CopySetting
{
    /// <summary>
    /// The default: Mod Saves copies by itself while the save set has no saves. Somebody who has played with
    /// separate saves since a version that could not copy keeps their list as it is.
    /// </summary>
    public const string Auto = "Auto";
    public const string No = "No";
    public const string Yes = "Yes";
    public const string Done = "Done";

    /// <summary>
    /// For test runs: copy from this save set (never from the player's own saves) into the set of
    /// this start, whatever the config file says, and leave the config file alone.
    /// </summary>
    public const string CommandLineOption = "-modsaves-copyfrom";

    /// <summary>For test runs, beside <see cref="CommandLineOption"/>: "Auto" copies by the default's rule.</summary>
    public const string RuleOption = "-modsaves-copyrule";

    /// <summary>
    /// The player's own saves are copied only when the config file lets it (Auto, Yes) and the save set is
    /// the config file's too: a start that names its set on the command line is a test run, and
    /// must keep away from the player's own saves and from the config file.
    /// </summary>
    public static CopyPlan Decide(
        string? setting,
        string saveSet,
        bool saveSetFromCommandLine,
        string? copyFrom,
        string? copyRule = null,
        SettingsFault? fault = null
    )
    {
        if (string.IsNullOrEmpty(saveSet) || SaveSetNames.Problem(saveSet) != null)
        {
            return Skip("there is no separate save set");
        }
        if (fault != null)
        {
            // It may have been the line that says No.
            return Skip($"line {fault.Line} of the settings file is not understood");
        }
        if (copyFrom != null)
        {
            if (SaveSetNames.Problem(copyFrom) != null)
            {
                return Skip($"{CommandLineOption}: {SaveSetNames.Problem(copyFrom)}");
            }
            if (
                saveSet.StartsWith(copyFrom, StringComparison.OrdinalIgnoreCase)
                || copyFrom.StartsWith(saveSet, StringComparison.OrdinalIgnoreCase)
            )
            {
                return Skip($"{CommandLineOption}: \"{copyFrom}\" and \"{saveSet}\" share their start");
            }
            return new CopyPlan(
                true, copyFrom, false, $"from the save set \"{copyFrom}\" (command line)", copyRule != null && Is(copyRule, Auto));
        }
        if (saveSetFromCommandLine)
        {
            return Skip("the save set was named on the command line");
        }
        if (Is(setting, Yes))
        {
            return new CopyPlan(true, string.Empty, true, "CopyOwnSaves = Yes");
        }
        if (Is(setting, Auto))
        {
            return new CopyPlan(true, string.Empty, true, "unless it has saves already (CopyOwnSaves = Auto)", OnlyIfUnused: true);
        }
        return Skip($"CopyOwnSaves = {setting}");
    }

    /// <summary>
    /// What CopyOwnSaves is to be after a copy, or null to leave it. Yes is also written before the first save goes
    /// in (Startup.StillOwed), so a copy cut short is finished at the next start.
    /// </summary>
    /// <param name="told">Whether the player has seen the message about this result.</param>
    public static string? After(CopyPlan plan, CopyResult result, bool told) =>
        !plan.RecordDone
            ? null
            : result.Outcome switch
            {
                CopyOutcome.Complete => Done,
                CopyOutcome.Incomplete => Yes,
                // The offer ends only once the player knows that nothing was copied and how to ask for it.
                CopyOutcome.SetInUse when told => No,
                _ => null,
            };

    /// <summary>Whether the word is one of the setting's four; anything else is told to the player.</summary>
    public static bool IsKnown(string? setting) => Is(setting, Auto) || Is(setting, Yes) || Is(setting, No) || Is(setting, Done);

    private static bool Is(string? setting, string value) =>
        string.Equals(setting?.Trim(), value, StringComparison.OrdinalIgnoreCase);

    private static CopyPlan Skip(string reason) => new(false, string.Empty, false, reason);
}
