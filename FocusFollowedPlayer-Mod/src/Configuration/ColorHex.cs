using System;
using System.Globalization;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer;

/// <summary>
/// The hex text of a colour for the F1 config menu (PROJECT_RULES 12, user 2026-11-16: every colour setting has a hex box that is synced both
/// ways with the red / green / blue sliders). Pure: three channels 0 - 255 and the text "#RRGGBB"; the drawer (ColorDrawer) does the Unity part.
/// </summary>
internal static class ColorHex
{
    /// "#RRGGBB" (upper case) of three channels; each is clamped to 0 - 255.
    public static string Format(int r, int g, int b)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ColorHex.Format(r={r}, g={g}, b={b})");
        { var returnedAt18 = "#" + Clamp(r).ToString("X2", CultureInfo.InvariantCulture) + Clamp(g).ToString("X2", CultureInfo.InvariantCulture) + Clamp(b).ToString("X2", CultureInfo.InvariantCulture); if (RuleLog.IsOn()) ModLog.Verbose($"ColorHex.Format: returns {returnedAt18} (line 18)"); return returnedAt18; }
    }

    /// Reads "#RRGGBB" or "RRGGBB" (any case, spaces around are ignored). Expected outcome: false for anything else, with the channels 0.
    public static bool TryParse(string text, out int r, out int g, out int b)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ColorHex.TryParse(text={text})");
        r = g = b = 0;
        if (text == null)
        {
            { if (RuleLog.IsOn()) ModLog.Verbose($"ColorHex.TryParse: returns false (line 28) - inputs (text={text})"); return false; }
        }

        string t = text.Trim();
        if (t.StartsWith("#", StringComparison.Ordinal))
        {
            t = t.Substring(1);
        }

        if (t.Length != 6)
        {
            { if (RuleLog.IsOn()) ModLog.Verbose($"ColorHex.TryParse: returns false (line 39) - inputs (text={text})"); return false; }
        }

        int v;
        if (!int.TryParse(t, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out v))
        {
            { if (RuleLog.IsOn()) ModLog.Verbose($"ColorHex.TryParse: returns false (line 45) - inputs (text={text})"); return false; }
        }

        // Stryker disable once Bitwise : the & 0xFF mask makes >> and >>> give the same byte (equivalent mutant)
        r = (v >> 16) & 0xFF;
        // Stryker disable once Bitwise : the & 0xFF mask makes >> and >>> give the same byte (equivalent mutant)
        g = (v >> 8) & 0xFF;
        b = v & 0xFF;
        { if (RuleLog.IsOn()) ModLog.Verbose($"ColorHex.TryParse: returns true (line 53) - inputs (text={text})"); return true; }
    }

    private static int Clamp(int v)
    {
        if (RuleLog.IsOn()) ModLog.Every("ColorHex.Clamp", 2d, $"ColorHex.Clamp(v={v})");
        // Stryker disable once Equality : at exactly 0 and exactly 255 both branches return the same number (equivalent mutant)
        { var returnedAt60 = v < 0 ? 0 : (v > 255 ? 255 : v); if (RuleLog.IsOn()) ModLog.Every("ColorHex.Clamp:60", 2d, $"ColorHex.Clamp: returns {returnedAt60} (line 60)"); return returnedAt60; }
    }
}
