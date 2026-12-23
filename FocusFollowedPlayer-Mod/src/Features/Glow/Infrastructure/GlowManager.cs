using System;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Core;
using KydlCore.Common;
using UnityEngine;

namespace FocusFollowedPlayer.Glow;

/// <summary>
///     Thin glowing outline around the followed player. The outline itself (the three renderer clones, the shader, the
///     bones that follow) is KydlCore's KyOutline (1.3.0, user 2026-12-16: moved to Core, SteveTheTroll's rage aura
///     uses it too); this class finds the player, decides when the glow shows and gives KyOutline the settings.
/// </summary>
public class GlowManager : MonoBehaviour
{
    private const float FindInterval = 0.25f;
    private const float LookSeconds = 1f;

    private Component _target; // the followed Player
    private KyOutline _outline;
    private float _nextFind;
    private float _nextLook;
    private (Color Color, float Width, bool ThroughWalls) _look;
    private bool _wasInRange = true;
    private RangeGate _rangeGate; // same dead-zone logic as the arrow (see RangeGate)

    private void Update()
    {
        try
        {
            Component wanted = ModSettings.Active && ModSettings.GlowEnabled.Value ? FindTarget() : null;
            if (wanted != _target)
            {
                FFLog.Verbose("Glow: target changed '" + NameOf(_target) + "' -> '" + NameOf(wanted) + "'");
                ClearOutline();
                _target = wanted;
                _nextLook = 0f;
                _wasInRange = true;
                _rangeGate.Reset();
            }

            // beyond the glow range the glow is off (the arrow takes over)
            bool inRange = _target != null && InGlowRange(_target);
            if (_target != null)
            {
                ApplyLook();
                if (_outline != null)
                {
                    _outline.Visible = inRange;
                }
            }

            _wasInRange = inRange;
            if (RuleLog.IsOn())
            {
                ModLog.Every("GlowManager.Update", RuleLog.StatusSeconds,
                    $"GlowManager.Update: target={NameOf(_target)}, in range={inRange}, outline={_outline != null}");
            }
        }
        catch (Exception ex)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("GlowManager.catch", RuleLog.StatusSeconds, $"GlowManager: caught " +
                    $"{ex.GetType().FullName}: {ex.Message}");
            }
            FFLog.ErrorThrottled("Glow.Update", "Glow update failed", ex);
        }
    }

    /// Gives the settings to the outline: at once when one of them changed, else once a second (nothing to do then).
    private void ApplyLook()
    {
        Color c = ModSettings.GlowColor.Value;
        float i = ModSettings.GetGlowIntensity();
        var look = (new Color(c.r * i, c.g * i, c.b * i, 1f), ModSettings.GlowWidth.Value,
            ModSettings.GlowThroughWalls.Value);
        if (!look.Equals(_look) || Time.time >= _nextLook)
        {
            _look = look;
            _nextLook = Time.time + LookSeconds;
            _outline = KyOutline.Show(_target.gameObject, _look.Color, _look.Width, _look.ThroughWalls);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("GlowManager.ApplyLook", RuleLog.StatusSeconds, $"GlowManager.ApplyLook: {look}");
        }
    }

    private bool InGlowRange(Component target)
    {
        Player local = Player.m_localPlayer;
        bool inRange;
        if (local == null || target == null)
        {
            inRange = false;
        }
        else if (ModSettings.AllowGlowAtAnyDistance.Value)
        {
            // AllowGlowAtAnyDistance overrides the glow distance (and the sync setting). The arrow keeps its own range.
            _rangeGate.Reset();
            inRange = true;
        }
        else
        {
            // real distance + dead zone around the limit: the arrow decides the same way, so near the limit neither of
            // them flickers on/off
            float distance = Vector3.Distance(local.transform.position, target.transform.position);
            inRange = _rangeGate.Evaluate(distance, ModSettings.GlowRange());
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("GlowManager.InGlowRange", RuleLog.StatusSeconds, $"GlowManager.InGlowRange: returns " +
                $"{inRange}");
        }
        return inRange;
    }

    private static string NameOf(Component c)
    {
        var p = c as Player;
        string nameOf = c == null ? "<none>" : p != null ? p.GetPlayerName() : c.name;
        if (RuleLog.IsOn())
        {
            ModLog.Every("GlowManager.NameOf", RuleLog.StatusSeconds, $"GlowManager.NameOf: returns {nameOf}");
        }
        return nameOf;
    }

    private Component FindTarget()
    {
        string name = ModSettings.FollowedPlayer.Value;
        Component found = null;
        if (!string.IsNullOrEmpty(name))
        {
            // cached target only while it is still the followed player (else the old glow lingers after switching)
            var cached = _target as Player;
            if (cached != null && Time.time < _nextFind && cached.GetPlayerName() == name)
            {
                found = cached;
            }
            else
            {
                _nextFind = Time.time + FindInterval;
                foreach (Player p in Player.GetAllPlayers())
                {
                    if (p != null && p != Player.m_localPlayer && p.GetPlayerName() == name)
                    {
                        found = p;
                        break;
                    }
                }

                if (found == null && FFLog.IsVerbose)
                {
                    FFLog.Every("glow-notloaded", 15f,
                        "Glow: followed player '" + name + "' is not loaded nearby, no glow");
                }
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("GlowManager.FindTarget", RuleLog.StatusSeconds, $"GlowManager.FindTarget: returns " +
                $"{NameOf(found)}");
        }
        return found;
    }

    private void ClearOutline()
    {
        if (_target != null)
        {
            KyOutline.Hide(_target.gameObject);
        }

        _outline = null;
        if (RuleLog.IsOn())
        {
            ModLog.Every("GlowManager.ClearOutline", RuleLog.StatusSeconds, $"GlowManager.ClearOutline: " +
                $"target={NameOf(_target)}");
        }
    }

    private void OnDestroy()
    {
        ModLog.Verbose($"GlowManager.OnDestroy: target={NameOf(_target)}");
        ClearOutline();
    }
}
