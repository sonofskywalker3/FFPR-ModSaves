using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using XGamingRuntime;

namespace ModSaves;

/// <summary>
/// Xbox app copies: the game opens its cloud-save containers by fixed name ("System", "Slot",
/// "Slot1" to "Slot20", "Slot22") through the Xbox runtime. Every call that names a container
/// gets the save set's prefix, and container listings show the game only the save set's
/// containers, under their usual names.
///
/// This class touches XGamingRuntime types, which Steam builds do not have: it is only loaded
/// when Plugin has found the runtime.
/// </summary>
internal static class XboxSaves
{
    private static readonly string[] ContainerNameMethods =
    {
        nameof(SDK.XGameSaveCreateContainer),
        nameof(SDK.XGameSaveDeleteContainer),
        nameof(SDK.XGameSaveDeleteContainerAsync),
        nameof(SDK.XGameSaveGetContainerInfo),
    };

    public static void Apply(Harmony harmony)
    {
        var rename = new HarmonyMethod(typeof(XboxSaves), nameof(RenameContainer));
        MethodInfo[] calls = typeof(SDK).GetMethods(BindingFlags.Public | BindingFlags.Static);
        foreach (string name in ContainerNameMethods)
        {
            MethodInfo[] named = Array.FindAll(calls, call => call.Name == name);
            if (named.Length == 0)
            {
                Startup.RequireNative(null, name);
            }
            foreach (MethodInfo method in named)
            {
                Startup.RequireNative(method);
                harmony.Patch(method, prefix: rename);
            }
        }
        CheckRenaming();
        harmony.Patch(
            Listing(nameof(SDK.XGameSaveEnumerateContainerInfoByName)),
            prefix: new HarmonyMethod(typeof(XboxSaves), nameof(RenameListingPrefix)),
            postfix: new HarmonyMethod(typeof(XboxSaves), nameof(ShowOnlySaveSet)),
            transpiler: new HarmonyMethod(typeof(XboxSaves), nameof(GiveTheListItsType))
        );
        harmony.Patch(
            Listing(nameof(SDK.XGameSaveEnumerateContainerInfo)),
            prefix: new HarmonyMethod(typeof(XboxSaves), nameof(ListingPrefix)),
            postfix: new HarmonyMethod(typeof(XboxSaves), nameof(ShowOnlySaveSet)),
            transpiler: new HarmonyMethod(typeof(XboxSaves), nameof(GiveTheListItsType))
        );
    }

    private static MethodInfo Listing(string name)
    {
        MethodInfo? listing = AccessTools.Method(typeof(SDK), name);
        Startup.RequireNative(listing, name);
        return listing!;
    }

    /// <summary>
    /// Every save the game makes is written into a container that XGameSaveCreateContainer opened, so this one
    /// renaming must work. It is tried with no provider: the SDK turns that down itself, before the runtime.
    /// </summary>
    private static void CheckRenaming()
    {
        renamed = null;
        SDK.XGameSaveCreateContainer(null, SaveSetNames.GameContainers[0], out _);
        if (renamed != Startup.SaveSet + SaveSetNames.GameContainers[0])
        {
            throw new InvalidOperationException("the game's cloud-save containers could not be renamed");
        }
    }

    /// <summary>The last name a container call was given, for <see cref="CheckRenaming"/>.</summary>
    private static string? renamed;

    /// <summary>
    /// Harmony runs a copy of the generated wrapper, and a wrapper that hands back an array cannot run: it makes
    /// the array without saying of what (see <see cref="XboxLists"/>). Without this a patched listing is always empty.
    /// </summary>
    private static IEnumerable<CodeInstruction> GiveTheListItsType(IEnumerable<CodeInstruction> instructions)
    {
        ConstructorInfo typed = AccessTools.Constructor(
            typeof(Il2CppReferenceArray<XGameSaveContainerInfo>),
            new[] { typeof(IntPtr) }
        );
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Newobj)
            {
                instruction.operand = typed; // the wrapper's only new object
            }
            yield return instruction;
        }
    }

    /// <summary>
    /// The one stored name the copy is opening for reading on this thread: a call with exactly that
    /// name is passed on as given. Set around a single call. See <see cref="XboxCopy"/>.
    /// </summary>
    [ThreadStatic]
    internal static string? RawName;

    /// <summary>True while the copy lists every container on this thread: that one listing is not filtered.</summary>
    [ThreadStatic]
    internal static bool RawListing;

    /// <summary>
    /// If the name cannot be made, the call loses its provider and its name: the SDK turns that down itself (see
    /// <see cref="CheckRenaming"/>), so a save fails and the game says so, rather than going anywhere else.
    /// </summary>
    private static void RenameContainer(MethodBase __originalMethod, ref XGameSaveProviderHandle __0, ref string containerName)
    {
        if (RawName != null && RawName == containerName && __originalMethod.Name == nameof(SDK.XGameSaveCreateContainer))
        {
            // Only XGameSaveCreateContainer is ever called this way: the copy opens a container to read it.
            return;
        }
        try
        {
            XboxCopy.BeforeGameCall(__0);
            string original = containerName;
            renamed = containerName = SaveSetNames.ToStored(original, Startup.SaveSet);
            Startup.Logger.LogDebug($"{__originalMethod.Name}: {original} -> {containerName}");
        }
        catch (Exception e)
        {
            __0 = null!;
            containerName = string.Empty;
            Startup.Logger.LogError($"{__originalMethod.Name} is refused, its container could not be renamed: {e}");
        }
    }

    private static void RenameListingPrefix(XGameSaveProviderHandle __0, ref string containerNamePrefix)
    {
        XboxCopy.BeforeGameCall(__0);
        containerNamePrefix = SaveSetNames.ToStored(containerNamePrefix ?? string.Empty, Startup.SaveSet);
    }

    private static void ListingPrefix(XGameSaveProviderHandle __0)
    {
        if (!RawListing)
        {
            XboxCopy.BeforeGameCall(__0);
        }
    }

    private static void ShowOnlySaveSet(ref Il2CppReferenceArray<XGameSaveContainerInfo> containerInfos)
    {
        if (RawListing || containerInfos == null)
        {
            return;
        }
        var kept = new List<XGameSaveContainerInfo>();
        foreach (XGameSaveContainerInfo info in containerInfos)
        {
            if (SaveSetNames.IsInSet(info.Name, Startup.SaveSet))
            {
                info.Name = SaveSetNames.ToGame(info.Name, Startup.SaveSet);
                kept.Add(info);
            }
        }
        var result = new Il2CppReferenceArray<XGameSaveContainerInfo>(kept.Count);
        for (int i = 0; i < kept.Count; i++)
        {
            result[i] = kept[i];
        }
        containerInfos = result;
    }
}
