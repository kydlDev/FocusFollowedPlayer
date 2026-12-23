// RareErrors.cs - Errors of code that runs very often: written at most once in ten seconds per place, ...

using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;

namespace FocusFollowedPlayer;

/// <summary>
///     Errors of code that runs very often: written at most once in ten seconds per place, also with the debug log off.
/// </summary>
internal static class RareErrors
{
    private const float PauseSeconds = 10f;
    private static readonly Dictionary<string, float> NextAllowed = new();

    /// <summary>Expected outcome: true when that place may write its error now.</summary>
    internal static bool IsDue(string where)
    {
        float now = Time.realtimeSinceStartup;
        bool due = !NextAllowed.TryGetValue(where, out float next) || now >= next;
        if (due)
        {
            NextAllowed[where] = now + PauseSeconds;
        }

        ModLog.Verbose($"RareErrors.IsDue: returns {due} for {where}");
        return due;
    }
}
