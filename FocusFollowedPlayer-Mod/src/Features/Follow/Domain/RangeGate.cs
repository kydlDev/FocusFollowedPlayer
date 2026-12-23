using System;
using FocusFollowedPlayer.Core;

namespace FocusFollowedPlayer;

/// <summary>
///     "Is the target inside the range?" with a small dead zone around the limit. Glow and arrow both use this with the
///     same raw distance, so near the limit neither of them flickers on/off, and with the shared (synced) range they
///     switch over at the same moment.
/// </summary>
public struct RangeGate
{
    private bool _hasState;
    private bool _inside;

    /// <summary>
    ///     Forget the last answer (target changed, glow/arrow was off): the next call is a plain comparison.
    /// </summary>
    public void Reset()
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
    public bool Evaluate(float distance, float range)
    {
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RangeGate.Evaluate", RuleLog.StatusSeconds, $"RangeGate.Evaluate(distance={distance}, " +
                                                                       $"range={range})");
        }

        if (!_hasState)
        {
            _hasState = true;
            _inside = distance <= range;
            bool evaluate = _inside;
            if (RuleLog.IsOn())
            {
                RuleLog.Every("RangeGate.Evaluate:34", RuleLog.StatusSeconds, $"RangeGate.Evaluate: returns " +
                                                                              $"{evaluate}");
            }

            return evaluate;
        }

        float margin = Math.Min(5f, Math.Max(1f, range * 0.05f));
        if (_inside)
        {
            if (distance > range + margin)
            {
                _inside = false;
            }
        }
        else if (distance <= range - margin)
        {
            _inside = true;
        }

        bool evaluateResult = _inside;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("RangeGate.Evaluate:46", RuleLog.StatusSeconds, $"RangeGate.Evaluate: returns " +
                                                                          $"{evaluateResult}");
        }

        return evaluateResult;
    }
}
