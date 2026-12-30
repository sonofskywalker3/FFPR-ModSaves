using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace ModSaves;

/// <summary>A Windows message box: it needs nothing of the game's.</summary>
internal static class WindowsBox
{
    private const string Title = "Mod Saves";
    private const uint Error = 0x10, Warning = 0x30, SetForeground = 0x10000, Topmost = 0x40000;
    private const int LanguageMask = 0x3FF; // the language without its country

    /// <summary>Shows the text and waits for the player's OK.</summary>
    internal static void Stop(string text) => MessageBoxW(IntPtr.Zero, text, Title, Error | SetForeground | Topmost);

    /// <summary>Shows the text while the game goes on. <paramref name="read"/> is called after the player's OK.</summary>
    internal static void Beside(string text, Action read)
    {
        var thread = new Thread(() =>
        {
            if (MessageBoxW(IntPtr.Zero, text, Title, Warning | SetForeground | Topmost) != 0)
            {
                read();
            }
        });
        thread.IsBackground = true;
        thread.Start();
    }

    /// <summary>Windows' own language, for a text shown when the game cannot say its.</summary>
    internal static int Language() => SafetyStopText.FromWindows(GetUserDefaultUILanguage() & LanguageMask);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBoxW(IntPtr owner, string text, string caption, uint type);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern ushort GetUserDefaultUILanguage();
}
