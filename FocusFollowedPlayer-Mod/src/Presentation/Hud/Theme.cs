using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Glow;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Gui;

/// <summary>Valheim-like palette, style helpers and Norse font lookup.</summary>
public static class Theme
{
    // palette (Valheim: dark panels, gold/orange text)
    public static readonly Color Panel      = new(0.075f, 0.058f, 0.043f, 0.95f);
    public static readonly Color PanelLight = new(0.125f, 0.098f, 0.072f, 0.95f);
    public static readonly Color PanelHover = new(0.190f, 0.145f, 0.098f, 0.95f);
    public static readonly Color Border     = new(0.45f, 0.33f, 0.17f, 0.95f);
    public static readonly Color Gold       = new(1.00f, 0.72f, 0.36f, 1f);
    public static readonly Color GoldDim    = new(0.72f, 0.52f, 0.26f, 1f);
    public static readonly Color Text       = new(0.90f, 0.85f, 0.75f, 1f);
    public static readonly Color TextDim    = new(0.60f, 0.55f, 0.47f, 1f);
    public static readonly Color Track      = new(0.03f, 0.025f, 0.02f, 1f);
    public static readonly Color OnDark     = new(0.10f, 0.07f, 0.03f, 1f);

    private const string FontPath = "Assets/FocusFollowedPlayer/Fonts/Norse.otf";
    private const string FontBoldPath = "Assets/FocusFollowedPlayer/Fonts/Norsebold.otf";

    private static FontAsset _regular, _bold;
    private static bool _fontsTried;

    // ---------- style helpers ----------
    public static void Radius(VisualElement e, float r)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Theme.Radius", 2d)) ModLog.Every("Theme.Radius", 2d, $"Theme.Radius(e={e}, r={r})");
        e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r;
        e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
    }

    public static void Borders(VisualElement e, float w, Color c)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Theme.Borders", 2d)) ModLog.Every("Theme.Borders", 2d, $"Theme.Borders(e={e}, w={w}, c={c})");
        e.style.borderTopWidth = w; e.style.borderRightWidth = w;
        e.style.borderBottomWidth = w; e.style.borderLeftWidth = w;
        e.style.borderTopColor = c; e.style.borderRightColor = c;
        e.style.borderBottomColor = c; e.style.borderLeftColor = c;
    }

    public static void Padding(VisualElement e, float v, float h)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Theme.Padding", 2d)) ModLog.Every("Theme.Padding", 2d, $"Theme.Padding(e={e}, v={v}, h={h})");
        e.style.paddingTop = v; e.style.paddingBottom = v;
        e.style.paddingLeft = h; e.style.paddingRight = h;
    }

    public static void Margin(VisualElement e, float top, float bottom)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"Theme.Margin(e={e}, top={top}, bottom={bottom})");
        e.style.marginTop = top; e.style.marginBottom = bottom;
    }

    public static void Fade(VisualElement e, params string[] props)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"Theme.Fade(e={e})");
        var names = new System.Collections.Generic.List<StylePropertyName>();
        foreach (var p in props) names.Add(new StylePropertyName(p));
        e.style.transitionProperty = names;
        e.style.transitionDuration = new System.Collections.Generic.List<TimeValue> { new(0.12f, TimeUnit.Second) };
    }

    public static Label MakeLabel(string text, float size, Color color, bool title = false)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Theme.MakeLabel", 2d)) ModLog.Every("Theme.MakeLabel", 2d, $"Theme.MakeLabel(text={text}, size={size}, color={color}, title={title})");
        var l = new Label(text);
        l.pickingMode = PickingMode.Ignore;
        l.style.fontSize = size;
        l.style.color = color;
        l.style.whiteSpace = WhiteSpace.NoWrap;
        if (title) SetFont(l, true);
        { var returnedAt82 = l; if (RuleLog.IsOn() && ModLog.IsDue("Theme.MakeLabel:82", 2d)) ModLog.Every("Theme.MakeLabel:82", 2d, $"Theme.MakeLabel: returns {returnedAt82} (line 82)"); return returnedAt82; }
    }

    // ---------- fonts ----------
    public static void SetFont(VisualElement e, bool bold)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Theme.SetFont", 2d)) ModLog.Every("Theme.SetFont", 2d, $"Theme.SetFont(e={e}, bold={bold})");
        EnsureFonts();
        var f = bold ? (_bold ?? _regular) : _regular;
        if (f != null) e.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromSDFFont(f));
    }

    private static void EnsureFonts()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Theme.EnsureFonts", 2d)) ModLog.Every("Theme.EnsureFonts", 2d, $"Theme.EnsureFonts() - tried={_fontsTried}");
        if (_fontsTried) { if (RuleLog.IsOn() && ModLog.IsDue("Theme.EnsureFonts:97", 2d)) ModLog.Every("Theme.EnsureFonts:97", 2d, $"Theme.EnsureFonts: returns (line 97) - when _fontsTried: _fontsTried={(_fontsTried)}"); return; }
        _fontsTried = true;

        var reg = ShaderProvider.LoadOptional<Font>(FontPath);
        var bold = ShaderProvider.LoadOptional<Font>(FontBoldPath);

        FFLog.Verbose("Theme: fonts from bundle: regular=" + (reg != null) + ", bold=" + (bold != null));

        if (reg == null || bold == null)
        {
            // Valheim's own fonts, if the game exposes the source font file
            foreach (var a in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (a == null || a.sourceFontFile == null) continue;
                var n = a.name.ToLowerInvariant();
                if (!n.Contains("norse")) continue;
                if (n.Contains("bold")) { if (bold == null) bold = a.sourceFontFile; }
                else if (reg == null) reg = a.sourceFontFile;
            }
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
            {
                if (f == null) continue;
                var n = f.name.ToLowerInvariant();
                if (!n.Contains("norse")) continue;
                if (n.Contains("bold")) { if (bold == null) bold = f; }
                else if (reg == null) reg = f;
            }
        }

        if (reg == null && bold == null)
        {
            FFLog.Warn("Norse font not found. Put Norse.otf / Norsebold.otf in " +
                "Assets/FocusFollowedPlayer/Fonts in the Unity project and rebuild the bundle.");
            { if (RuleLog.IsOn() && ModLog.IsDue("Theme.EnsureFonts:130", 2d)) ModLog.Every("Theme.EnsureFonts:130", 2d, $"Theme.EnsureFonts: returns (line 130) - Norse regular={(reg != null)}, bold={(bold != null)}: no font"); return; }
        }

        if (reg != null) _regular = FontAsset.CreateFontAsset(reg);
        if (bold != null) _bold = FontAsset.CreateFontAsset(bold);
        if (_regular == null) _regular = _bold;
        FFLog.Verbose("Theme: font assets ready: regular=" + (_regular != null) + ", bold=" + (_bold != null) +
            " (sources: '" + (reg != null ? reg.name : "-") + "' / '" + (bold != null ? bold.name : "-") + "')");
    }
}
