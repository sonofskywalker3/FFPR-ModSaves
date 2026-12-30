using System;
using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Common;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using XGamingRuntime;

namespace ModSaves;

/// <summary>
/// The Xbox runtime's three calls that hand back an array. Their generated wrappers cannot run: each makes its
/// answer with "new Il2CppReferenceArray" without saying of what, and .NET stops with a TypeLoadException (seen on
/// FINAL FANTASY II 1.2.1.0 with BepInEx 6.0.0-pre.2; FINAL FANTASY's wrappers read the same). The game does not
/// use them, so only a plugin's call fails. This does what they do, up to the array, and gives it its type.
/// Harmony's patches of the calls run as for any other caller.
/// </summary>
internal static class XboxLists
{
    internal static int Containers(XGameSaveProviderHandle provider, out Il2CppReferenceArray<XGameSaveContainerInfo>? infos)
    {
        int result = Invoke(nameof(SDK.XGameSaveEnumerateContainerInfo), out IntPtr array, provider);
        infos = array == IntPtr.Zero ? null : new Il2CppReferenceArray<XGameSaveContainerInfo>(array);
        return result;
    }

    internal static int Blobs(XGameSaveContainerHandle container, out Il2CppReferenceArray<XGameSaveBlobInfo>? infos)
    {
        int result = Invoke(nameof(SDK.XGameSaveEnumerateBlobInfo), out IntPtr array, container);
        infos = array == IntPtr.Zero ? null : new Il2CppReferenceArray<XGameSaveBlobInfo>(array);
        return result;
    }

    internal static int Read(
        XGameSaveContainerHandle container,
        Il2CppReferenceArray<XGameSaveBlobInfo> infos,
        out Il2CppReferenceArray<XGameSaveBlob>? blobs
    )
    {
        int result = Invoke(nameof(SDK.XGameSaveReadBlobData), out IntPtr array, container, infos);
        blobs = array == IntPtr.Zero ? null : new Il2CppReferenceArray<XGameSaveBlob>(array);
        return result;
    }

    /// <summary>A static call of the SDK that takes the given objects and then a place for its array.</summary>
    private static unsafe int Invoke(string name, out IntPtr array, params Il2CppObjectBase[] given)
    {
        MethodInfo method =
            AccessTools.Method(typeof(SDK), name) ?? throw new MissingMethodException(nameof(SDK), name);
        FieldInfo field =
            Il2CppInteropUtils.GetIl2CppMethodInfoPointerFieldForGeneratedMethod(method)
            ?? throw new MissingFieldException(nameof(SDK), name);
        var native = (IntPtr)field.GetValue(null)!;
        IntPtr made = IntPtr.Zero;
        IntPtr thrown = IntPtr.Zero;
        void** arguments = stackalloc void*[given.Length + 1];
        for (int i = 0; i < given.Length; i++)
        {
            arguments[i] = (void*)IL2CPP.Il2CppObjectBaseToPtrNotNull(given[i]);
        }
        arguments[given.Length] = &made;
        IntPtr answer = IL2CPP.il2cpp_runtime_invoke(native, IntPtr.Zero, arguments, ref thrown);
        Il2CppException.RaiseExceptionIfNecessary(thrown);
        GC.KeepAlive(given);
        array = made;
        return *(int*)IL2CPP.il2cpp_object_unbox(answer);
    }
}
