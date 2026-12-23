using System;
using System.Collections.Generic;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Core;
using FocusFollowedPlayer.Portals;
using FocusFollowedPlayer.Presentation.Hub.Registration;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace FocusFollowedPlayer.Gui;

/// <summary>
///     Small text notifications on the right side of the screen, on the shared UI panel of KydlCore (its font, colours
///     and scaling). Position, size and duration come from the [Notifications] settings (F6, tab Alerts). Pixel values
///     are for a screen 1080 pixels high and grow with the screen, like the menu.
/// </summary>
public class NotificationHud : MonoBehaviour
{
    private const int MaxLines = 5;
    private const int BorderPixels = 2;
    private const int CornerPixels = 4;
    private const int LineGapPixels = 4;
    private const float FadeSeconds = 1f;
    private const float PreviewOpacity = 0.6f;
    private const float BoxPadding = 10f; // the box reaches this far beyond the text on every side

    // the UI panel can be missing very early: try again now and then, not every frame
    private const float BuildRetrySeconds = 5f;

    private static readonly Color BackgroundColor = new(0.07f, 0.06f, 0.05f, 0.85f);
    private static readonly List<Line> Lines = new();

    private VisualElement _box;
    private bool _failureLogged;
    private float _nextBuildAttempt;
    private Line _preview;

    private void Update()
    {
        try
        {
            bool preview = HubTabs.AlertsPreview;
            bool needed = Lines.Count > 0 || preview || _box != null;
            if (needed && EnsureBuilt())
            {
                Place();
                ShowLines();
                Resize(_preview, ModSettings.NotifyFontSize.Value);
                _preview.Box.style.display = preview ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (RuleLog.IsOn())
            {
                ModLog.Every("NotificationHud.Update", RuleLog.StatusSeconds,
                    $"NotificationHud.Update: {Lines.Count} line(s), preview={preview}, built={_box != null}");
            }
        }
        catch (InvalidOperationException ex)
        {
            if (RareErrors.IsDue("NotificationHud.Update"))
            {
                ModLog.Error($"NotificationHud.Update: caught {ex.GetType().FullName}: {ex.Message}, " +
                             $"skipped this time {ex.StackTrace}");
            }
        }
        catch (NullReferenceException ex)
        {
            if (RareErrors.IsDue("NotificationHud.Update"))
            {
                ModLog.Error($"NotificationHud.Update: caught {ex.GetType().FullName}: {ex.Message}, " +
                             $"skipped this time {ex.StackTrace}");
            }
        }
    }

    private void OnDestroy()
    {
        ModLog.Verbose($"NotificationHud.OnDestroy: {Lines.Count} line(s), built={_box != null}");
        Lines.Clear();
        _box?.RemoveFromHierarchy();
        _box = null;
    }

    /// <summary>
    ///     Queues a line: normal text and a highlighted part. Update draws it. Expected outcome: the line is on the
    ///     screen for the time of the settings; the oldest one goes when there are too many.
    /// </summary>
    public static void Show(string prefix, string bold)
    {
        if (string.IsNullOrEmpty(prefix) && string.IsNullOrEmpty(bold))
        {
            ModLog.Verbose($"NotificationHud.Show: nothing to show (prefix={prefix}, bold={bold})");
            return;
        }

        Lines.Add(new Line(prefix, bold));
        if (Lines.Count > MaxLines)
        {
            Lines[0].Box?.RemoveFromHierarchy();
            Lines.RemoveAt(0);
        }

        ModLog.Verbose($"NotificationHud.Show: {prefix}{bold}, {Lines.Count} line(s)");
    }

    /// Distance from the right edge (pixels) and height (percent of the screen).
    private void Place()
    {
        _box.style.right = ModSettings.NotifyOffsetX.Value;
        _box.style.top = Length.Percent(ModSettings.NotifyOffsetY.Value);
        if (RuleLog.IsOn())
        {
            ModLog.Every("NotificationHud.Place", RuleLog.StatusSeconds,
                $"NotificationHud.Place: right {ModSettings.NotifyOffsetX.Value}, top " +
                $"{ModSettings.NotifyOffsetY.Value} %");
        }
    }

    private void ShowLines()
    {
        float duration = ModSettings.NotifyDuration.Value;
        float size = ModSettings.NotifyFontSize.Value;
        for (int i = Lines.Count - 1; i >= 0; i--)
        {
            Line line = Lines[i];
            float left = duration - (Time.unscaledTime - line.Start);
            if (left < 0f)
            {
                line.Box?.RemoveFromHierarchy();
                Lines.RemoveAt(i);
                continue;
            }

            if (line.Box == null)
            {
                Draw(line);
            }

            Resize(line, size);
            line.Box.style.opacity = Mathf.Clamp01(left / FadeSeconds);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("NotificationHud.ShowLines", RuleLog.StatusSeconds,
                $"NotificationHud.ShowLines: {Lines.Count} line(s) for {duration} s, size {size}");
        }
    }

    private bool EnsureBuilt()
    {
        if (_box == null && Time.unscaledTime >= _nextBuildAttempt)
        {
            _nextBuildAttempt = Time.unscaledTime + BuildRetrySeconds;
            VisualElement root = KyUi.Root;
            if (root != null)
            {
                Build(root);
            }
            else if (!_failureLogged)
            {
                _failureLogged = true; // once, not on every retry
                ModLog.Warn($"NotificationHud: the UI panel is not ready, trying again every {BuildRetrySeconds} s");
            }
            else
            {
                // told once already
            }
        }

        bool built = _box != null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("NotificationHud.EnsureBuilt", RuleLog.StatusSeconds,
                $"NotificationHud.EnsureBuilt: returns {built}");
        }

        return built;
    }

    private void Build(VisualElement root)
    {
        _box = new VisualElement { name = "ffp-notifications", pickingMode = PickingMode.Ignore };
        _box.style.position = Position.Absolute;
        _box.style.flexDirection = FlexDirection.Column;
        _box.style.alignItems = Align.FlexEnd;
        root.Insert(0, _box); // below the menu
        _preview = new Line(PortalTracker.LinePrefix(Loc.T("focusfollowedplayer_example_player")),
            Loc.T("focusfollowedplayer_example_portal"));
        Draw(_preview);
        _preview.Box.style.opacity = PreviewOpacity;
        _failureLogged = false;
        ModLog.Verbose($"NotificationHud.Build: made, {root.childCount} element(s) on the panel");
    }

    /// One notification: dark background, gold border, the text on one line.
    private void Draw(Line line)
    {
        var box = new VisualElement { pickingMode = PickingMode.Ignore };
        box.style.backgroundColor = BackgroundColor;
        box.style.flexDirection = FlexDirection.Row;
        box.style.alignItems = Align.Center;
        box.style.marginTop = LineGapPixels;
        UiKit.Pad(box, BoxPadding, BoxPadding);
        UiKit.Borders(box, BorderPixels, UiKit.Gold);
        UiKit.Radius(box, CornerPixels);
        line.Texts = new[]
        {
            UiKit.TextLabel(line.Prefix, TextRole.Name), UiKit.TextLabel(line.Bold, TextRole.Value)
        };
        foreach (Label text in line.Texts)
        {
            text.pickingMode = PickingMode.Ignore;
            text.style.whiteSpace = WhiteSpace.Pre;
            box.Add(text);
        }

        line.Box = box;
        _box.Add(box);
        ModLog.Verbose($"NotificationHud.Draw: '{line.Prefix}{line.Bold}'");
    }

    private static void Resize(Line line, float size)
    {
        foreach (Label text in line.Texts)
        {
            text.style.fontSize = size;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("NotificationHud.Resize", RuleLog.StatusSeconds, $"NotificationHud.Resize: {size}");
        }
    }

    /// One queued line and, once it is drawn, its box.
    private sealed class Line
    {
        internal Line(string prefix, string bold)
        {
            Prefix = prefix ?? "";
            Bold = bold ?? "";
            Start = Time.unscaledTime;
            ModLog.Verbose($"NotificationHud.Line: '{Prefix}{Bold}' at {Start:0.0} s");
        }

        internal string Prefix { get; }
        internal string Bold { get; }
        internal float Start { get; }
        internal VisualElement Box { get; set; }
        internal Label[] Texts { get; set; }
    }
}
