using System.Collections.Generic;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Glow;
using FocusFollowedPlayer.Presentation.Hub.Registration;
using UnityEngine;
using UnityEngine.UIElements;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Gui;

/// <summary>
/// Small text notifications on the right side of the screen (UI Toolkit, own panel below the menu).
/// Position / size / duration come from the [Notifications] config (also in the menu, "Alerts" tab).
/// Pixel values are in the 1920x1080 reference resolution and scale with the screen (same as the menu).
/// </summary>
public class NotificationHud : MonoBehaviour
{
    private class Msg { public string Prefix; public string Bold; public float Start; public VisualElement Box; public Label[] Labels; }

    private static readonly List<Msg> _msgs = new();
    private const int MaxLines = 5;
    private const float FadeSeconds = 1f;

    private PanelSettings _panel;
    private GameObject _go;
    private VisualElement _box;
    private VisualElement _previewBox;
    private Label[] _previewLabels;

    // The UI root can be unavailable (e.g. very early / UI Toolkit not ready). Retry now and then, not every frame.
    private const float BuildRetrySeconds = 5f;
    private float _nextBuildAttempt;
    private bool _buildFailureLogged;

    private static readonly Color BackgroundColor = new(0.07f, 0.06f, 0.05f, 0.85f);
    private const float BoxPadding = 10f;   // the box (background + border) reaches 10 px beyond the text on every side

    /// <summary>Queue a line: normal text + a bold part (drawn with the bold font). Drawn from Update.</summary>
    public static void Show(string prefix, string bold)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"Msg.Show(prefix={prefix}, bold={bold})");
        if (string.IsNullOrEmpty(prefix) && string.IsNullOrEmpty(bold)) { if (RuleLog.IsOn()) ModLog.Verbose($"Msg.Show: returns (line 44) - inputs (prefix={prefix}, bold={bold})"); return; }
        _msgs.Add(new Msg { Prefix = prefix, Bold = bold, Start = Time.unscaledTime });
        if (_msgs.Count > MaxLines)
        {
            var old = _msgs[0];
            if (old.Box != null) old.Box.RemoveFromHierarchy();
            _msgs.RemoveAt(0);
        }
        FFLog.Verbose("NotificationHud: " + prefix + bold);
    }

    private void Update()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Msg.Update", 2d)) ModLog.Every("Msg.Update", 2d, $"Msg.Update() - messages={_msgs.Count}, box={(_box != null)}");
        try
        {
            bool preview = HubTabs.AlertsPreview;
            if (_msgs.Count == 0 && !preview && _box == null) { if (RuleLog.IsOn() && ModLog.IsDue("Msg.Update:61", 2d)) ModLog.Every("Msg.Update:61", 2d, $"Msg.Update: returns (line 61) - when _msgs.Count == 0 && !preview && _box == null: _msgs.Count={(_msgs.Count)}, preview={(preview)}, _box={(_box)}"); return; }   // nothing to show, nothing built yet
            if (!EnsureBuilt()) { if (RuleLog.IsOn() && ModLog.IsDue("Msg.Update:62", 2d)) ModLog.Every("Msg.Update:62", 2d, $"Msg.Update: returns (line 62) - UI not built yet, next try in {_nextBuildAttempt - Time.unscaledTime:0.0} s"); return; }

            float dur = ModSettings.NotifyDuration.Value;
            float size = ModSettings.NotifyFontSize.Value;

            // placement: right edge distance (px) and height (% of the screen)
            _box.style.right = ModSettings.NotifyOffsetX.Value;
            _box.style.top = Length.Percent(ModSettings.NotifyOffsetY.Value);

            for (int i = _msgs.Count - 1; i >= 0; i--)
            {
                var m = _msgs[i];
                float age = Time.unscaledTime - m.Start;
                if (age > dur)
                {
                    if (m.Box != null) m.Box.RemoveFromHierarchy();
                    _msgs.RemoveAt(i);
                    continue;
                }
                if (m.Box == null)
                {
                    m.Box = MakeBox(m.Prefix, m.Bold, size, out m.Labels);
                    _box.Add(m.Box);
                }
                for (int k = 0; k < m.Labels.Length; k++) m.Labels[k].style.fontSize = size;
                m.Box.style.opacity = Mathf.Clamp01((dur - age) / FadeSeconds);
            }

            // example line while the Alerts tab is open, so the position can be adjusted
            for (int k = 0; k < _previewLabels.Length; k++) _previewLabels[k].style.fontSize = size;
            _previewBox.style.display = preview ? DisplayStyle.Flex : DisplayStyle.None;
        }
        catch (System.Exception ex)
        {
            if (ModLog.IsDue("NotificationHud.catch:94", 5d)) ModLog.Every("NotificationHud.catch:94", 5d, $"NotificationHud: caught {ex.GetType().FullName}: {ex.Message} (line 94) - the step is skipped this time and tried again later");
            FFLog.ErrorThrottled("NotificationHud.Update", "Notification update failed", ex);
        }
    }

    private bool EnsureBuilt()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Msg.EnsureBuilt", 2d)) ModLog.Every("Msg.EnsureBuilt", 2d, $"Msg.EnsureBuilt() - box={(_box != null)}, next attempt in {_nextBuildAttempt - Time.unscaledTime:0.0} s");
        if (_box != null) { if (RuleLog.IsOn() && ModLog.IsDue("Msg.EnsureBuilt:103", 2d)) ModLog.Every("Msg.EnsureBuilt:103", 2d, $"Msg.EnsureBuilt: returns true (line 103) - when _box != null: _box={(_box)}"); return true; }
        if (Time.unscaledTime < _nextBuildAttempt) { if (RuleLog.IsOn() && ModLog.IsDue("Msg.EnsureBuilt:104", 2d)) ModLog.Every("Msg.EnsureBuilt:104", 2d, $"Msg.EnsureBuilt: returns false (line 104) - when Time.unscaledTime < _nextBuildAttempt: Time.unscaledTime={(Time.unscaledTime)}, _nextBuildAttempt={(_nextBuildAttempt)}"); return false; }

        _panel = ScriptableObject.CreateInstance<PanelSettings>();
        _panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
        _panel.referenceResolution = new Vector2Int(1920, 1080);
        _panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
        _panel.match = 0.5f;
        _panel.sortingOrder = 31900;   // below the menu (32000)
        var theme = ShaderProvider.LoadOptional<ThemeStyleSheet>("Assets/FocusFollowedPlayer/FocusFollowedPlayerTheme.tss");
        if (theme != null) _panel.themeStyleSheet = theme;

        _go = new GameObject(Plugin.ObjPrefix + "Notifications");
        DontDestroyOnLoad(_go);
        _go.SetActive(false);
        var doc = _go.AddComponent<UIDocument>();
        doc.panelSettings = _panel;
        _go.SetActive(true);

        var root = doc.rootVisualElement;
        if (root == null)
        {
            _nextBuildAttempt = Time.unscaledTime + BuildRetrySeconds;
            if (!_buildFailureLogged)
            {
                _buildFailureLogged = true;   // once, not on every retry
                FFLog.Error("NotificationHud: UI Toolkit root not available, trying again every " +
                    BuildRetrySeconds.ToString("0") + " s.");
            }
            Destroy(_go); _go = null;
            Destroy(_panel); _panel = null;
            { if (RuleLog.IsOn() && ModLog.IsDue("Msg.EnsureBuilt:134", 2d)) ModLog.Every("Msg.EnsureBuilt:134", 2d, $"Msg.EnsureBuilt: returns false (line 134) - UI Toolkit root missing, retry in {BuildRetrySeconds} s"); return false; }
        }
        _buildFailureLogged = false;

        root.style.position = Position.Absolute;
        root.style.left = 0; root.style.top = 0; root.style.right = 0; root.style.bottom = 0;
        root.pickingMode = PickingMode.Ignore;   // never blocks the game / the mouse
        Theme.SetFont(root, false);

        _box = new VisualElement();
        _box.pickingMode = PickingMode.Ignore;
        _box.style.position = Position.Absolute;
        _box.style.flexDirection = FlexDirection.Column;
        _box.style.alignItems = Align.FlexEnd;
        root.Add(_box);

        _previewBox = MakeBox(Portals.PortalTracker.LinePrefix("Example"), "Example Portal", ModSettings.NotifyFontSize.Value, out _previewLabels);
        _previewBox.style.opacity = 0.6f;
        _previewBox.style.display = DisplayStyle.None;
        _box.Add(_previewBox);

        FFLog.Verbose("NotificationHud: UI built");
        { if (RuleLog.IsOn() && ModLog.IsDue("Msg.EnsureBuilt:156", 2d)) ModLog.Every("Msg.EnsureBuilt:156", 2d, $"Msg.EnsureBuilt: returns true (line 156) - UI built, font size {ModSettings.NotifyFontSize.Value}"); return true; }
    }

    /// <summary>One notification: dark background + gold border, 10 px padding around the text.</summary>
    private static VisualElement MakeBox(string prefix, string bold, float size, out Label[] labels)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Msg.MakeBox", 2d)) ModLog.Every("Msg.MakeBox", 2d, $"Msg.MakeBox(prefix={prefix}, bold={bold}, size={size})");
        var box = new VisualElement();
        box.pickingMode = PickingMode.Ignore;
        box.style.backgroundColor = BackgroundColor;
        Theme.Padding(box, BoxPadding, BoxPadding);
        Theme.Borders(box, 2, Theme.Gold);
        Theme.Radius(box, 4);
        box.style.marginTop = 4;

        var row = new VisualElement();
        row.pickingMode = PickingMode.Ignore;
        row.style.flexDirection = FlexDirection.Row;
        row.style.alignItems = Align.Center;
        box.Add(row);

        var normal = Theme.MakeLabel(prefix, size, Color.white);
        var strong = Theme.MakeLabel(bold, size, Color.white, true);   // true = bold font of the bundle
        row.Add(normal);
        row.Add(strong);
        labels = new[] { normal, strong };
        { var returnedAt182 = box; if (RuleLog.IsOn() && ModLog.IsDue("Msg.MakeBox:182", 2d)) ModLog.Every("Msg.MakeBox:182", 2d, $"Msg.MakeBox: returns {returnedAt182} (line 182)"); return returnedAt182; }
    }

    private void OnDestroy()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"Msg.OnDestroy() - messages={_msgs.Count}, go={(_go != null)}, panel={(_panel != null)}");
        _msgs.Clear();
        if (_go != null) Destroy(_go);
        if (_panel != null) Destroy(_panel);
    }
}
