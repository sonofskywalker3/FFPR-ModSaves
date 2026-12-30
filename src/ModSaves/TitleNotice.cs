using System;
using System.Runtime.CompilerServices;
using FfprShared;
using HarmonyLib;
using Last.UI.KeyInput;
using UnityEngine;
using UnityEngine.UI;

namespace ModSaves;

/// <summary>
/// A message on the title screen, for as long as the title is up: that the game will save into the player's own saves.
/// On a map (<see cref="PlayerNotice"/>) it would come too late, after an autosave or a setting changed on the title.
/// The title has no message window, so this draws its own text on a dark band, in the font of the title's texts.
/// When the title cannot be hooked or drawn on, <see cref="Told"/> stays false and the message comes on the map.
/// </summary>
internal static class TitleNotice
{
    private const string Name = "modsaves-title-notice";
    private const int FontSize = 32;
    private const float SecondsToRead = 2f;
    private const float Top = -30f; // from the top edge of the screen
    private const float SidePadding = 40f, EdgePadding = 20f;
    private static readonly Color32 Dark = new(0, 0, 24, 210);
    private static readonly Vector2 TopCentre = new(0.5f, 1f), Centre = new(0.5f, 0.5f);

    private static Func<int, string> message = _ => string.Empty;
    private static bool failed;
    private static float shownSince = -1f;

    /// <summary>The player has had the message on the screen long enough to see it.</summary>
    internal static bool Told { get; private set; }

    /// <summary>Never throws.</summary>
    internal static void Install(Harmony harmony, Func<int, string> text)
    {
        message = text;
        try
        {
            Hook(harmony);
        }
        catch (Exception e)
        {
            Startup.Logger.LogError($"Nothing can be shown on the title; the message comes on the map: {e}");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Hook(Harmony harmony)
    {
        var update = AccessTools.Method(typeof(TitleWindowController), nameof(TitleWindowController.Update));
        Startup.RequireNative(update, nameof(TitleWindowController));
        harmony.Patch(update, prefix: new HarmonyMethod(typeof(TitleNotice), nameof(BeforeUpdate)));
    }

    /// <summary>Before the title looks at the keys: nothing chosen on it can come before the message.</summary>
    private static void BeforeUpdate(TitleWindowController __instance)
    {
        if (failed)
        {
            return;
        }
        try
        {
            // the copyright line is there from the first picture of the title to its last
            if (__instance.view?.CopyrightText is not { } line || line == null || !line.isActiveAndEnabled)
            {
                return;
            }
            Transform screen = line.canvas.rootCanvas.transform;
            Transform? band = screen.Find(Name);
            if (band == null)
            {
                band = Draw(screen, line);
                shownSince = Time.realtimeSinceStartup;
            }
            Fit(band.Cast<RectTransform>(), screen.Cast<RectTransform>(), line);
            if (!Told && Time.realtimeSinceStartup - shownSince > SecondsToRead)
            {
                Told = true;
                Startup.Logger.LogInfo("Told the player on the title.");
            }
        }
        catch (Exception e)
        {
            failed = true;
            Startup.Logger.LogError($"The title does not take the message; it comes on the map: {e}");
        }
    }

    private static Transform Draw(Transform screen, Text line)
    {
        var band = new GameObject(Name) { layer = line.gameObject.layer };
        var image = band.AddComponent<Image>();
        image.color = Dark;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.SetParent(screen, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = TopCentre;
        rect.anchoredPosition = new Vector2(0f, Top);

        var words = new GameObject(Name + "-text") { layer = band.layer };
        var text = words.AddComponent<Text>();
        text.fontSize = FontSize;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.color = Color.white;
        text.rectTransform.SetParent(rect, false);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = Centre;
        return rect;
    }

    /// <summary>Each time: the game sets its texts' font, and the player the language, while the title is up.</summary>
    private static void Fit(RectTransform band, RectTransform screen, Text line)
    {
        var text = band.GetComponentInChildren<Text>();
        text.font = line.font;
        text.text = message(MessageBand.GameLanguage());
        float width = Math.Min(text.preferredWidth, screen.rect.width - 4 * SidePadding);
        text.rectTransform.sizeDelta = new Vector2(width, 0f); // the height below is that of the text in this width
        band.sizeDelta = new Vector2(width + 2 * SidePadding, text.preferredHeight + 2 * EdgePadding);
    }
}
