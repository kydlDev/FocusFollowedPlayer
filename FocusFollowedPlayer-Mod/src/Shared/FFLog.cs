using System;
using System.Collections.Generic;
using KydlCore.Common;
using UnityEngine;
using FocusFollowedPlayer.Core;

namespace FocusFollowedPlayer;

/// <summary>
/// The mod's logging entry point: the shared ModLog (BepInEx prefixes every line with the mod name; Verbose lines only
/// when [DebugLog] Enable is on) plus the per-frame helpers ModLog does not have: throttled (once per N seconds per
/// key) and debounced (written after a value stops changing) lines.
/// </summary>
public static class FFLog
{
    static readonly Dictionary<string, float> NextAllowed = new Dictionary<string, float>();

    sealed class Pending { public string Msg; public float At; }
    static readonly Dictionary<string, Pending> PendingLines = new Dictionary<string, Pending>();
    static readonly List<string> FlushKeys = new List<string>();

    const float DebounceSeconds = 0.4f;

    /// <summary>True when [DebugLog] Enable is on.</summary>
    public static bool IsVerbose { get { return ModLog.DebugOn; } }

    public static void Warn(string msg) { ModLog.Warn(msg); }

    public static void Error(string msg) { ModLog.Error(msg); }

    public static void Error(string msg, Exception ex) { ModLog.Error(msg + " | " + ex); }

    /// <summary>Error with exception, at most once per <paramref name="seconds"/> per key (for per-frame
    /// code).</summary>
    public static void ErrorThrottled(string key, string msg, Exception ex, float seconds = 10f)
    {
        if (RuleLog.IsOn()) ModLog.Every("Pending.ErrorThrottled", RuleLog.StatusSeconds, $"Pending.ErrorThrottled(ke" +
            $"y={key}, msg={msg}, ex={ex}, seconds={seconds})");
        if (Allowed("E:" + key, seconds)) Error(msg, ex);
    }

    public static void Verbose(string msg) { ModLog.Verbose(msg); }

    /// <summary>Verbose, but at most once per <paramref name="seconds"/> per key (for per-frame code).</summary>
    public static void Every(string key, float seconds, string msg)
    {
        if (RuleLog.IsOn()) ModLog.Every("Pending.Every", RuleLog.StatusSeconds, $"Pending.Every(key={key}, " +
            $"seconds={seconds}, msg={msg})");
        if (IsVerbose && Allowed("V:" + key, seconds)) Verbose(msg);
    }

    /// <summary>Verbose, written only after the value stops changing for a moment (slider drags would produce hundreds
    /// of lines). Call Flush() every frame.</summary>
    public static void Debounced(string key, string msg)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"Pending.Debounced(key={key}, msg={msg})");
        if (!IsVerbose)
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"Pending.Debounced: returns - inputs (key={key}, msg={msg})");
            return;
        }
        Pending p;
        if (!PendingLines.TryGetValue(key, out p)) { p = new Pending(); PendingLines[key] = p; }
        p.Msg = msg;
        p.At = Time.realtimeSinceStartup;
    }

    public static void Flush()
    {
        if (RuleLog.IsOn()) ModLog.Every("Pending.Flush", RuleLog.StatusSeconds, $"Pending.Flush() - pending " +
            $"lines={PendingLines.Count}");
        if (PendingLines.Count == 0)
        {
            if (RuleLog.IsOn()) ModLog.Every("Pending.Flush:62", RuleLog.StatusSeconds, $"Pending.Flush: returns - " +
                $"when PendingLines.Count == 0: PendingLines.Count={(PendingLines.Count)}");
            return;
        }
        float now = Time.realtimeSinceStartup;
        FlushKeys.Clear();
        foreach (var kv in PendingLines)
            if (now - kv.Value.At >= DebounceSeconds) FlushKeys.Add(kv.Key);
        for (int i = 0; i < FlushKeys.Count; i++)
        {
            Verbose(PendingLines[FlushKeys[i]].Msg);
            PendingLines.Remove(FlushKeys[i]);
        }
    }

    static bool Allowed(string key, float seconds)
    {
        if (RuleLog.IsOn()) ModLog.Every("Pending.Allowed", RuleLog.StatusSeconds, $"Pending.Allowed(key={key}, " +
            $"seconds={seconds})");
        float now = Time.realtimeSinceStartup;
        float next;
        if (NextAllowed.TryGetValue(key, out next) && now < next)
        {
            if (RuleLog.IsOn()) ModLog.Every("Pending.Allowed:79", RuleLog.StatusSeconds, $"Pending.Allowed: returns " +
                $"false - inputs (key={key}, seconds={seconds})");
            return false;
        }
        NextAllowed[key] = now + seconds;
        if (RuleLog.IsOn()) ModLog.Every("Pending.Allowed:81", RuleLog.StatusSeconds, $"Pending.Allowed: returns " +
            $"true - inputs (key={key}, seconds={seconds})");
        return true;
    }
}
