using System;
using System.Collections.Concurrent;
using FfprShared;
using HarmonyLib;
using Last.Map;

namespace ModSaves;

/// <summary>
/// Tells the player what a copy did (<see cref="CopyMessage"/>) and what is wrong with the settings
/// (<see cref="SettingsMessage"/>), one after the other, from the first time the party can be moved: the title has no
/// window for it, and a message shown while a save loads is lost. A game where that window cannot be hooked or shown
/// gets the text in a Windows box beside it. It is hooked only in a start that has something to say.
/// </summary>
internal static class PlayerNotice
{
    private const float ShowSeconds = 8f;
    private static readonly ConcurrentQueue<Notice> Waiting = new();
    private static volatile bool hooked;

    /// <param name="Text">The text in the given language, or null for nothing to say.</param>
    /// <param name="Shown">Called when the player has the text before them; not when it never got there.</param>
    private sealed record Notice(Func<int, string?> Text, Action Shown);

    /// <summary>Never throws: whatever is wrong with the game's window, the saves are kept apart and copied.</summary>
    internal static void Install(Harmony harmony)
    {
        try
        {
            MessageBand.Install(harmony, e => Startup.Logger.LogError($"The message's band: {e}"));
            var play = AccessTools.Method(typeof(FieldMap), nameof(FieldMap.UpdatePlayerStatePlay));
            Startup.RequireNative(play);
            harmony.Patch(play, postfix: new HarmonyMethod(typeof(PlayerNotice), nameof(PlayPostfix)));
            hooked = true;
        }
        catch (Exception e)
        {
            Startup.Logger.LogError($"The game cannot be made to show Mod Saves' messages; Windows will: {e}");
        }
    }

    /// <summary>From any thread; the message is made and shown on the game's own.</summary>
    internal static void Tell(Func<int, string?> text, Action? shown = null)
    {
        var notice = new Notice(text, shown ?? (() => { }));
        if (hooked)
        {
            Waiting.Enqueue(notice);
        }
        else
        {
            TellBeside(notice);
        }
    }

    private static void PlayPostfix()
    {
        if (Waiting.IsEmpty)
        {
            return;
        }
        Notice? notice = null;
        try
        {
            if (MessageBand.FreeWindow() is not { } window || !Waiting.TryDequeue(out notice))
            {
                return;
            }
            if (notice.Text(MessageBand.GameLanguage()) is { } text)
            {
                MessageBand.Show(window, text, ShowSeconds, e => Startup.Logger.LogError($"The message is shown without its band: {e}"));
                Startup.Logger.LogInfo($"Told the player: {text.Replace("\n", " ")}");
                Done(notice);
            }
        }
        catch (Exception e)
        {
            Startup.Logger.LogError($"A message cannot be shown in the game; Windows shows it: {e}");
            hooked = false;
            if (notice != null)
            {
                TellBeside(notice);
            }
            while (Waiting.TryDequeue(out Notice? next))
            {
                TellBeside(next);
            }
        }
    }

    private static void TellBeside(Notice notice)
    {
        try
        {
            if (notice.Text(WindowsBox.Language()) is { } text)
            {
                WindowsBox.Beside(text, () => Done(notice));
                Startup.Logger.LogInfo($"Told the player beside the game: {text.Replace("\n", " ")}");
            }
        }
        catch (Exception e)
        {
            Startup.Logger.LogError($"A message cannot be shown at all: {e}");
        }
    }

    /// <summary>What follows from the player knowing it; its failure is no reason to show the text again.</summary>
    private static void Done(Notice notice)
    {
        try
        {
            notice.Shown();
        }
        catch (Exception e)
        {
            Startup.Logger.LogError($"After a message: {e}");
        }
    }
}
