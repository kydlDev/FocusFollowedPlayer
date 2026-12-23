// ColorHex.cs - The hex text of a colour for the F1 config menu (PROJECT_RULES 12, user 2026-11-16: ...

using System;
using System.Globalization;
using FocusFollowedPlayer.Core;

namespace FocusFollowedPlayer;

/// <summary>
///     The hex text of a colour for the F1 config menu (PROJECT_RULES 12, user 2026-11-16: every colour setting has a
///     hex box that is synced both ways with the red / green / blue sliders). Pure: three channels 0 - 255 and the text
///     "#RRGGBB"; the drawer (ColorDrawer) does the Unity part.
/// </summary>
internal static class ColorHex
{
    /// The highest value of a channel.
    internal const int Full = 255;

    private const int HexDigits = 6;
    private const int RedShift = 16;
    private const int GreenShift = 8;

    /// "#RRGGBB" (upper case) of three channels; each is clamped to 0 - 255.
    internal static string Format(int r, int g, int b)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ColorHex.Format(r={r}, g={g}, b={b})");
        }

        string format = string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", Clamp(r), Clamp(g),
            Clamp(b));
        if (RuleLog.IsOn())
        {
            RuleLog.Verbose($"ColorHex.Format: returns {format}");
        }

        return format;
    }

    /// Reads "#RRGGBB" or "RRGGBB" (any case, spaces around are ignored). Expected outcome: false for anything else,
    /// with the channels 0.
    internal static bool TryParse(string text, out int r, out int g, out int b)
    {
        string digits = (text ?? "").Trim();
        if (digits.StartsWith("#", StringComparison.Ordinal))
        {
            digits = digits.Substring(1);
        }

        int all = 0;
        bool valid = digits.Length == HexDigits &&
                     int.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out all);
        // Stryker disable once Bitwise : the mask makes >> and >>> give the same byte (equivalent mutant)
        r = (all >> RedShift) & Full;
        // Stryker disable once Bitwise : the mask makes >> and >>> give the same byte (equivalent mutant)
        g = (all >> GreenShift) & Full;
        b = all & Full;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ColorHex.TryParse", RuleLog.StatusSeconds,
                $"ColorHex.TryParse: returns {valid} for '{text}': {r}, {g}, {b}");
        }

        return valid;
    }

    private static int Clamp(int v)
    {
        int clamped = Math.Max(0, Math.Min(Full, v));
        if (RuleLog.IsOn())
        {
            RuleLog.Every("ColorHex.Clamp", RuleLog.StatusSeconds, $"ColorHex.Clamp: returns {clamped} for {v}");
        }

        return clamped;
    }
}
