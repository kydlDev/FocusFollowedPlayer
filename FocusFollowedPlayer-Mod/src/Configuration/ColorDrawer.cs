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
    // What the player is typing in a hex box while it has the focus (a half-typed "#12" must not be overwritten by the
    // old colour)
    private static readonly Dictionary<string, string> Typing = new();

    /// ConfigurationManagerAttributes.CustomDrawer of a ConfigEntry of Color.
    public static void Draw(ConfigEntryBase entryBase)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ColorDrawer.Draw(entryBase={entryBase})");
        }

        var entry = entryBase as ConfigEntry<Color>;
        if (entry == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ColorDrawer.Draw: returns - inputs (entryBase={entryBase})");
            }

            return;
        }

        Color c = entry.Value;
        int r = Mathf.RoundToInt(c.r * 255f), g = Mathf.RoundToInt(c.g * 255f), b = Mathf.RoundToInt(c.b * 255f);
        string control = "ffp_hex_" + entryBase.Definition.Section + "_" + entryBase.Definition.Key;

        GUILayout.BeginHorizontal(GUILayout.ExpandWidth(true));
        Color before = GUI.color;
        GUI.color = new Color(c.r, c.g, c.b, 1f);
        GUILayout.Box(Texture2D.whiteTexture, GUILayout.Width(28), GUILayout.Height(18));
        GUI.color = before;

        string current = ColorHex.Format(r, g, b), shown = current, typed;
        if (GUI.GetNameOfFocusedControl() == control && Typing.TryGetValue(control, out typed))
        {
            shown = typed;
        }

        GUI.SetNextControlName(control);
        string now = GUILayout.TextField(shown, 7, GUILayout.Width(76));
        if (now != shown)
        {
            Typing[control] = now;
            int hr, hg, hb;
            if (ColorHex.TryParse(now, out hr, out hg, out hb))
            {
                r = hr;
                g = hg;
                b = hb;
            }
        }

        int sr = Mathf.RoundToInt(GUILayout.HorizontalSlider(r, 0f, 255f, GUILayout.Width(60)));
        int sg = Mathf.RoundToInt(GUILayout.HorizontalSlider(g, 0f, 255f, GUILayout.Width(60)));
        int sb = Mathf.RoundToInt(GUILayout.HorizontalSlider(b, 0f, 255f, GUILayout.Width(60)));
        GUILayout.EndHorizontal();

        if (sr != r || sg != g || sb != b)
        {
            r = sr;
            g = sg;
            b = sb;
            Typing.Remove(control); // a slider moved: the hex box shows the new colour again
        }

        var next = new Color(r / 255f, g / 255f, b / 255f, c.a);
        if (r != Mathf.RoundToInt(c.r * 255f) || g != Mathf.RoundToInt(c.g * 255f) || b != Mathf.RoundToInt(c.b * 255f))
        {
            entry.Value = next;
        }
    }
}
