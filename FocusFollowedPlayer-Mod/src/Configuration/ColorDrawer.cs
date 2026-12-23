// ColorDrawer.cs - The F1 (config manager) editor of a colour setting: a colour preview, a hex box ...

using System.Collections.Generic;
using BepInEx.Configuration;
using FocusFollowedPlayer.Core;
using KydlCore.Common;
using UnityEngine;

namespace FocusFollowedPlayer;

/// <summary>
///     The F1 (config manager) editor of a colour setting: a colour preview, a hex box ("#RRGGBB") and Red / Green /
///     Blue sliders, synced both ways (PROJECT_RULES 12, user 2026-11-16). Typing a valid hex moves the sliders; moving
///     a slider rewrites the hex. The alpha value of the setting is kept.
/// </summary>
internal static class ColorDrawer
{
    private const float SwatchWidth = 28f;
    private const float SwatchHeight = 18f;
    private const float HexWidth = 76f;
    private const float SliderWidth = 60f;
    private const int HexLength = 7;

    // What the player is typing in a hex box while it has the focus (a half-typed "#12" must not be overwritten by the
    // old colour)
    private static readonly Dictionary<string, string> Typing = new();

    /// ConfigurationManagerAttributes.CustomDrawer of a ConfigEntry of Color.
    internal static void Draw(ConfigEntryBase entryBase)
    {
        if (entryBase is ConfigEntry<Color> entry)
        {
            Color32 old = entry.Value;
            string control = "ffp_hex_" + entry.Definition.Section + "_" + entry.Definition.Key;
            GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true));
            Swatch(old);
            Color32 typed = HexBox(control, old);
            Color32 next = Sliders(typed);
            GUILayout.EndHorizontal();
            if (!Same(next, typed))
            {
                Typing.Remove(control); // a slider moved: the hex box shows the new colour again
            }

            if (!Same(next, old))
            {
                Color chosen = next;
                chosen.a = entry.Value.a;
                entry.Value = chosen;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ColorDrawer.Draw", RuleLog.StatusSeconds, $"ColorDrawer.Draw: {entryBase.Definition}");
        }
    }

    private static void Swatch(Color32 color)
    {
        Color before = GUI.color;
        GUI.color = new Color32(color.r, color.g, color.b, byte.MaxValue);
        GUILayout.Box(Texture2D.whiteTexture, GUILayout.Width(SwatchWidth), GUILayout.Height(SwatchHeight));
        GUI.color = before;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ColorDrawer.Swatch", RuleLog.StatusSeconds, $"ColorDrawer.Swatch: {color}");
        }
    }

    /// The hex box. Expected outcome: the colour typed now, or the given one while the text is no colour yet.
    private static Color32 HexBox(string control, Color32 color)
    {
        string shown = ColorHex.Format(color.r, color.g, color.b);
        if (GUI.GetNameOfFocusedControl() == control && Typing.TryGetValue(control, out string typing))
        {
            shown = typing;
        }

        GUI.SetNextControlName(control);
        string now = GUILayout.TextField(shown, HexLength, GUILayout.Width(HexWidth));
        Color32 typed = color;
        if (now != shown)
        {
            Typing[control] = now;
            if (ColorHex.TryParse(now, out int r, out int g, out int b))
            {
                typed = new Color32((byte)r, (byte)g, (byte)b, color.a);
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ColorDrawer.HexBox", RuleLog.StatusSeconds, $"ColorDrawer.HexBox: returns {typed}");
        }

        return typed;
    }

    private static Color32 Sliders(Color32 color)
    {
        var chosen = new Color32(Slider(color.r), Slider(color.g), Slider(color.b), color.a);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ColorDrawer.Sliders", RuleLog.StatusSeconds, $"ColorDrawer.Sliders: returns {chosen}");
        }

        return chosen;
    }

    private static byte Slider(byte channel)
    {
        float place = GUILayout.HorizontalSlider(channel, 0f, ColorHex.Full, GUILayout.Width(SliderWidth));
        byte chosen = (byte)Mathf.RoundToInt(place);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ColorDrawer.Slider", RuleLog.StatusSeconds, $"ColorDrawer.Slider: returns {chosen}");
        }

        return chosen;
    }

    private static bool Same(Color32 one, Color32 other)
    {
        bool same = one.r == other.r && one.g == other.g && one.b == other.b;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ColorDrawer.Same", RuleLog.StatusSeconds, $"ColorDrawer.Same: returns {same}");
        }

        return same;
    }
}
