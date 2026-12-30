using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ModSaves;

/// <summary>Where a folder really is, with every link on the way followed by Windows.</summary>
internal static class FinalPath
{
    private const uint ShareAll = 7, OpenExisting = 3, BackupSemantics = 0x02000000; // the last one opens folders
    private const int Longest = 32767;

    internal static string Of(string folder)
    {
        using SafeFileHandle handle = CreateFileW(folder, 0, ShareAll, IntPtr.Zero, OpenExisting, BackupSemantics, IntPtr.Zero);
        var path = new char[Longest];
        uint length = handle.IsInvalid ? 0 : GetFinalPathNameByHandleW(handle, path, Longest, 0);
        if (length == 0 || length > Longest)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"{folder} cannot be followed to where it leads");
        }
        return new string(path, 0, (int)length);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(
        string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle, [Out] char[] path, uint size, uint flags);
}
