using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Il2CppInterop.Common;
using Last.Management;

namespace ModSaves;

/// <summary>
/// Everything a start does: reads the settings, keeps the saves apart and prepares the copy. Runs inside
/// <see cref="Guard"/>, so whatever throws here closes the game.
/// </summary>
internal static class Startup
{
    /// <summary>
    /// The Xbox runtime's managed API, by assembly-qualified name: the name alone finds it only
    /// once something has loaded its assembly, and at plugin load nothing has (seen on FINAL
    /// FANTASY 1.2.1.0, Xbox app: the plain lookup failed and the plugin fell back to Steam mode).
    /// </summary>
    private const string XboxRuntimeType = "XGamingRuntime.SDK, XGamingRuntime";

    internal static ManualLogSource Logger = null!;

    /// <summary>The save set for this start, fixed here.</summary>
    internal static string SaveSet { get; private set; } = string.Empty;

    /// <summary>The copy this start makes into the save set, or null for none. Fixed here.</summary>
    internal static CopyPlan? Copy { get; private set; }

    /// <summary>True on Steam copies only: the copy is of files in the save folder.</summary>
    internal static bool CopyFolders { get; private set; }

    private static Settings settings = null!;
    private static bool toldUnwritable;

    internal static void KeepSavesApart()
    {
        Logger = BepInEx.Logging.Logger.CreateLogSource(Plugin.Name);
        settings = new Settings(
            GameFiles.SettingsPath,
            Plugin.DefaultSaveSet,
            $"## Settings file was created by plugin {Plugin.Name} v{Plugin.Version}",
            $"## Plugin GUID: {Plugin.Guid}",
            string.Empty
        );
        string[] args = Environment.GetCommandLineArgs();
        string? fromCommandLine = SaveSetNames.FromCommandLine(args);
        string? badName = fromCommandLine != null && SaveSetNames.Problem(fromCommandLine) != null ? fromCommandLine : null;
        SaveSet = badName != null ? Plugin.DefaultSaveSet : fromCommandLine ?? settings.SaveSet;
        string source = fromCommandLine != null ? " (from the command line)" : string.Empty;
        var harmony = new Harmony(Plugin.Guid);
        if (SaveSet.Length == 0)
        {
            Logger.LogWarning($"SaveSet is empty{source}: the game uses its normal saves.");
            PlayerNotice.Install(harmony);
            TitleNotice.Install(harmony, language => SettingsMessage.OwnSaves(language, GameFiles.Settings));
            PlayerNotice.Tell(language => TitleNotice.Told ? null : SettingsMessage.OwnSaves(language, GameFiles.Settings));
            return;
        }
        CopyPlan plan = CopySetting.Decide(
            settings.Copy,
            SaveSet,
            fromCommandLine != null,
            SaveSetNames.OptionValue(args, CopySetting.CommandLineOption),
            SaveSetNames.OptionValue(args, CopySetting.RuleOption),
            settings.Fault
        );
        Logger.LogInfo(plan.Run ? $"Saves will be copied into \"{SaveSet}\": {plan.Reason}." : $"No copy of saves: {plan.Reason}.");

        bool xbox = IsXboxCopy();
        Copy = plan.Run ? plan : null;
        CopyFolders = !xbox;
        harmony.PatchAll(typeof(SteamSaves));
        RequireNative(AccessTools.Method(typeof(SaveSlotManager), nameof(SaveSlotManager.GetSavePath)));
        if (xbox)
        {
            ApplyXbox(harmony);
        }
        if (plan.Run || settings.Fault != null || settings.Unwritable != null || badName != null)
        {
            PlayerNotice.Install(harmony);
        }
        TellAboutSettings(badName);
        Logger.LogInfo(
            xbox
                ? $"Xbox app copy: saves go to cloud containers prefixed \"{SaveSet}\"{source}."
                : $"Saves go to the \"{SaveSet}\" subfolder of the save folder{source}."
        );
    }

    private static void TellAboutSettings(string? badName)
    {
        if (badName != null)
        {
            Logger.LogError($"The save set on the command line cannot be used: {SaveSetNames.Problem(badName)}");
            PlayerNotice.Tell(language => SettingsMessage.BadName(language, badName, SaveSet));
        }
        if (settings.Fault is { } fault)
        {
            Logger.LogError($"Line {fault.Line} of the settings file is not understood: {fault.Text}");
            PlayerNotice.Tell(language => SettingsMessage.NotUnderstood(language, fault, SaveSet, GameFiles.Settings));
        }
        TellIfUnwritable();
    }

    /// <summary>Once a start.</summary>
    private static void TellIfUnwritable()
    {
        if (settings.Unwritable != null && !toldUnwritable)
        {
            toldUnwritable = true;
            Logger.LogError($"The settings file could not be written: {settings.Unwritable}");
            PlayerNotice.Tell(language => SettingsMessage.Unwritable(language, GameFiles.Settings));
        }
    }

    /// <summary>
    /// Whether this is an Xbox app copy. Throws when it is one and the runtime's types cannot be loaded. Any one sign
    /// below the game's folder is enough: a copy where the generated assembly is missing must not be taken for a Steam copy.
    /// </summary>
    private static bool IsXboxCopy()
    {
        string[] signs =
        {
            "MicrosoftGame.Config",
            Path.Combine("BepInEx", "interop", "XGamingRuntime.dll"),
            Path.Combine($"{Paths.ProcessName}_Data", "Plugins", "x86_64", "XGamingRuntimeThunks.dll"),
        };
        bool typesThere = Type.GetType(XboxRuntimeType, throwOnError: false) != null;
        if (!typesThere && Array.Exists(signs, sign => File.Exists(Path.Combine(Paths.GameRootPath, sign))))
        {
            throw new InvalidOperationException("This is an Xbox app copy, but the Xbox runtime's types could not be loaded.");
        }
        return typesThere;
    }

    /// <summary>
    /// Throws unless a patch of the method reaches the game's own code. Without the game's method behind it, Harmony
    /// patches only the generated wrapper, which the game never calls, and says nothing but a warning.
    /// </summary>
    internal static void RequireNative(MethodBase? method, string? name = null)
    {
        if (method == null || Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(method) == null)
        {
            throw new MissingMethodException($"The game has no {method?.Name ?? name ?? "such method"} any more.");
        }
    }

    /// <summary>
    /// Makes the copy <paramref name="plan"/> asks for, writes the setting down and has the player told. Never
    /// throws: a copy that cannot even start is a failed one, and is told like any other.
    /// </summary>
    internal static void MakeCopy(Func<ISaveStore> store, CopyPlan plan)
    {
        CopyResult result;
        try
        {
            result = SaveCopy.Run(store(), plan.OnlyIfUnused, () => StillOwed(plan));
        }
        catch (Exception e)
        {
            result = new CopyResult(
                CopyOutcome.Failed, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<LeftOutUnit>(), e.Message);
        }
        Report(result, plan);
        Record(plan, result, told: false);
        PlayerNotice.Tell(language => CopyMessage.Text(result, language), () => Record(plan, result, told: true));
    }

    /// <summary>
    /// A copy nobody asked for is about to begin: from now on it is asked for. Left at Auto, a copy cut
    /// short would find its own first files at the next start, take the set for a used one and never finish.
    /// So when this cannot be written down, it throws and nothing is copied.
    /// </summary>
    private static void StillOwed(CopyPlan plan)
    {
        if (plan.OnlyIfUnused && plan.RecordDone && !settings.SetCopy(CopySetting.Yes))
        {
            TellIfUnwritable();
            throw new IOException("the settings file cannot be written");
        }
    }

    /// <summary>Writes the setting down after a copy.</summary>
    private static void Record(CopyPlan plan, CopyResult result, bool told)
    {
        if (CopySetting.After(plan, result, told) is { } setting && !settings.SetCopy(setting))
        {
            TellIfUnwritable();
        }
    }

    /// <summary>What a copy did, in the log.</summary>
    private static void Report(CopyResult result, CopyPlan plan)
    {
        string from = plan.SourceSet.Length == 0 ? "your own saves" : $"the save set \"{plan.SourceSet}\"";
        string copied = result.Copied.Count == 0 ? "nothing" : string.Join(", ", result.Copied);
        Logger.LogInfo($"Copied from {from} into \"{SaveSet}\": {copied} ({result.Outcome}).");
        if (result.Occupied.Count > 0)
        {
            Logger.LogInfo($"Already in \"{SaveSet}\", left as they are: {string.Join(", ", result.Occupied)}.");
        }
        foreach (LeftOutUnit unit in result.LeftOut)
        {
            Logger.LogError($"Not copied: {unit.Name} ({unit.Reason}).");
        }
        if (result.Error != null)
        {
            Logger.LogWarning($"Nothing was copied: {result.Error}. It will be tried again at the next start.");
        }
    }

    /// <summary>
    /// Kept apart, and never inlined, so a Steam build (which has no XGamingRuntime)
    /// never has to resolve the Xbox types.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ApplyXbox(Harmony harmony)
    {
        XboxSaves.Apply(harmony);
        if (Copy != null)
        {
            XboxCloud.Watch(harmony);
        }
    }
}
