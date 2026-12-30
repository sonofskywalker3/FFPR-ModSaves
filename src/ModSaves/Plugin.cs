using BepInEx;
using BepInEx.Unity.IL2CPP;

namespace ModSaves;

/// <summary>
/// Gives modded play its own saves in the FINAL FANTASY Pixel Remasters.
///
/// Steam copies save to files: the save folder gets the save set's name as a subfolder.
/// Xbox app (Microsoft Store and PC Game Pass) copies save to cloud containers that sync to the
/// Xbox console: every container gets the save set's name in front, so the modded saves live in
/// containers the console's unmodded game never opens.
///
/// The work is not done here: <see cref="Guard"/> does it before BepInEx makes this class, so that nothing BepInEx
/// or another plugin does with it can fail first.
/// </summary>
[BepInPlugin(Guid, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Guid = "sonofskywalker3.ffpr.modsaves";
    public const string Name = "Mod Saves";
    public const string Version = "0.2.0";
    public const string DefaultSaveSet = "Mod";

    /// <summary>The save set of this start.</summary>
    internal static string SaveSet => Startup.SaveSet;

    public override void Load()
    {
    }
}
