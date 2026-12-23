// RangeGate.cs - "Is the target inside the range?" with a small dead zone around the limit. Glow and ...

using System;
using FocusFollowedPlayer.Core;

namespace FocusFollowedPlayer;

/// <summary>
///     "Is the target inside the range?" with a small dead zone around the limit. Glow and arrow both use this with the
///     same raw distance, so near the limit neither of them flickers on/off, and with the shared (synced) range they
///     switch over at the same moment.
/// </summary>
internal sealed class RangeGate
{
    private const float MarginPart = 0.05f;
    private const float SmallestMargin = 1f;
    private const float LargestMargin = 5f;

    private bool _hasState;
    private bool _inside;

    /// <summary>
    ///     Forget the last answer (target changed, glow/arrow was off): the next call is a plain comparison.
    /// </summary>
    internal void Reset()
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RangeGate.Reset", RuleLog.StatusSeconds, $"RangeGate.Reset() - was inside={_inside}");
        }

        _hasState = false;
    }

    /// <summary>
    ///     Inside when the distance is at most <paramref name="range" />. Once decided, the answer only flips after the
    ///     distance has moved past the limit by a few metres (5 % of the range, 1 - 5 m).
    /// </summary>
    internal bool Evaluate(float distance, float range)
    {
        float margin = Math.Min(LargestMargin, Math.Max(SmallestMargin, range * MarginPart));
        float limit = range;
        if (_hasState)
        {
            limit = _inside ? range + margin : range - margin;
        }

        _inside = distance <= limit;
        _hasState = true;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RangeGate.Evaluate", RuleLog.StatusSeconds,
                $"RangeGate.Evaluate: returns {_inside} for {distance} m, limit {limit} m");
        }

        return _inside;
    }
}
