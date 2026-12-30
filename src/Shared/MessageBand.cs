using System;
using HarmonyLib;
using Last.Management;
using Last.Message;
using Last.UI.Message;
using UnityEngine;
using UnityEngine.UI;

namespace FfprShared;

/// <summary>
/// A plugin's own message on a dark band above the party (catalogue C171): FF1 PR's fading message window
/// (<see cref="FadeMessageManager"/>), which draws bare text in the font of the game's language, with a band
/// behind it. The band lies in the window's CanvasGroup, so the game fades it with the text and it stops nobody.
/// </summary>
/// <remarks>Compiled into each plugin that has a message: Save Rescue must work with the others gone.</remarks>
internal static class MessageBand
{
    private const string Name = "ffpr-message-band";
    private const int FontSize = 36;
    private const float FadeSeconds = 0.5f;
    // from the middle of the 1920x1080 screen: under the place name's window (its lower edge is at about 375)
    // and, with four lines, still above the party
    private const float TextTop = 320f;
    private const float SidePadding = 40f, EdgePadding = 20f;
    private static readonly Color32 White = new(255, 255, 255, 255);
    private static readonly Color32 Dark = new(0, 0, 24, 210);
    private static readonly Vector2 Centre = new(0.5f, 0.5f), TopCentre = new(0.5f, 1f);

    private static Action<Exception>? tell;
    private static bool told;

    /// <param name="problem">Told, once, when the band could not follow its window; without it the error is not
    /// caught here.</param>
    internal static void Install(Harmony harmony, Action<Exception>? problem = null)
    {
        tell = problem;
        // where the window goes when a message has faded, and when the game ends one early
        foreach (string state in new[] { nameof(FadeMessageWindowController.EndWaitInit), nameof(FadeMessageWindowController.NoneInit) })
        {
            harmony.Patch(
                AccessTools.Method(typeof(FadeMessageWindowController), state),
                postfix: new HarmonyMethod(typeof(MessageBand), nameof(EndPostfix)));
        }
        // the manager's method: the controller's own one is compiled into it and never called (1.2.1.0)
        harmony.Patch(
            AccessTools.Method(typeof(FadeMessageManager), nameof(FadeMessageManager.UpdateController)),
            postfix: new HarmonyMethod(typeof(MessageBand), nameof(UpdatePostfix)));
    }

    /// <summary>The window when it can take a message; null before it exists or while it shows another (it would
    /// drop the new one).</summary>
    internal static FadeMessageManager? FreeWindow() =>
        FadeMessageManager.Instance is { } window && !window.IsPlaying() ? window : null;

    /// <summary>The language of the text the game has loaded, the mod's own lines included.</summary>
    internal static int GameLanguage() =>
        MessageManager.Instance is { } messages ? (int)messages.currentLanguage : MessageLanguage.En;

    /// <param name="problem">Told when the band could not be made: the text shows without it.</param>
    internal static void Show(FadeMessageManager window, string text, float seconds, Action<Exception> problem)
    {
        window.Play(text, FontSize, White, FadeSeconds, FadeSeconds, seconds, true, 0f, TextTop);
        try
        {
            AddBand(window, text);
        }
        catch (Exception e)
        {
            problem(e);
        }
    }

    private static void AddBand(FadeMessageManager window, string text)
    {
        var view = window.controller.view;
        Text label = view.messageText;
        // the window takes the text in at its next update; until then the band fits the text as it is set here
        view.canvasGroup.alpha = 0f;
        label.text = text;
        label.fontSize = FontSize;

        var band = new GameObject(Name) { layer = label.gameObject.layer };
        var image = band.AddComponent<Image>();
        image.color = Dark;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.SetParent(label.transform.parent, false);
        rect.SetAsFirstSibling(); // behind the text
        rect.anchorMin = rect.anchorMax = Centre;
        rect.pivot = TopCentre;
        Fit(rect, label);
        rect.localPosition = new Vector3(0f, TextTop + EdgePadding, 0f);
    }

    private static void Fit(RectTransform band, Text label) =>
        band.sizeDelta = new Vector2(label.preferredWidth + 2 * SidePadding, label.preferredHeight + 2 * EdgePadding);

    private static Transform? Find(FadeMessageWindowController window) =>
        window.view?.messageText is { } label && label != null ? label.transform.parent.Find(Name) : null;

    /// <summary>The game sets the label's font and line spacing for its language (<c>FontSelector</c>) when the label is
    /// first shown, which can be after the band was made: measured once, it was a line too short right after a load.</summary>
    private static void UpdatePostfix(FadeMessageManager __instance)
    {
        try
        {
            if (__instance.controller is { } window && Find(window) is { } band)
            {
                Fit(band.Cast<RectTransform>(), window.view.messageText);
            }
        }
        catch (Exception e) when (tell is not null)
        {
            Tell(e);
        }
    }

    /// <summary>Once: the update runs every frame, and the game's own messages go through here too.</summary>
    private static void Tell(Exception e)
    {
        if (!told)
        {
            told = true;
            tell?.Invoke(e);
        }
    }

    /// <summary>The window is the game's too: its next message has no band.</summary>
    private static void EndPostfix(FadeMessageWindowController __instance)
    {
        try
        {
            if (Find(__instance) is { } band)
            {
                UnityEngine.Object.Destroy(band.gameObject);
            }
        }
        catch (Exception e) when (tell is not null)
        {
            Tell(e);
        }
    }
}
