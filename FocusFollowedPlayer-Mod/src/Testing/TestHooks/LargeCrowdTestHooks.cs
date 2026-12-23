// LargeCrowdTestHooks.cs - TEST ONLY: many other players near, what does a frame cost?

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FocusFollowedPlayer.Configuration;
using KydlCore.Common;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FocusFollowedPlayer.Testing.TestHooks;

/// <summary>
///     TEST ONLY (user 2026-12-23: every mod gets a test with large amounts): puts stand-ins of other players into the
///     world, follows one of them and measures the frame time without and with the glow and the arrow.
/// </summary>
internal static class LargeCrowdTestHooks
{
    private const int Columns = 5;
    private const long OtherClient = 4711L; // the game removes a player object of this client that is not "me"
    private const float SpacingMetres = 2.5f;
    private const float MillisecondsPerSecond = 1000f;

    private static readonly List<Player> Built = new();
    private static readonly List<float> Frames = new();

    /// Puts `count` other players ("Tester 0", "Tester 1", ...) in front of the player. Expected outcome: "built N".
    [TestHook("FocusFollowedPlayer.largeBuild")]
    private static string Build(int count, int metres)
    {
        GameObject source = ZNetScene.instance.GetPrefab("Player");
        for (int i = 0; i < count; i++)
        {
            float dx = (i % Columns - Columns / 2f) * SpacingMetres;
            float dz = metres + i / Columns * SpacingMetres;
            GameObject go = Object.Instantiate(source, TestArena.InFront(dx, dz), Quaternion.identity);
            ZDO zdo = go.GetComponent<ZNetView>().GetZDO();
            zdo.Set(ZDOVars.s_playerName, "Tester " + i);
            zdo.SetOwner(OtherClient);
            Built.Add(go.GetComponent<Player>());
        }

        ModLog.Info($"LargeCrowd: built {count} other player(s)");
        return "built " + count;
    }

    /// Follows one of them ("" = nobody). Expected outcome: the name.
    [TestHook("FocusFollowedPlayer.largeFollow")]
    private static string Follow(string name)
    {
        ModSettings.FollowedPlayer.Value = name;
        ModLog.Info($"LargeCrowd: follows '{name}'");
        return ModSettings.FollowedPlayer.Value;
    }

    /// How many of them are still there.
    [TestHook("FocusFollowedPlayer.largeCount")]
    private static int Count()
    {
        int count = Built.Count(p => p != null);
        ModLog.Info($"LargeCrowd: {count} other player(s), {Player.GetAllPlayers().Count} player(s) in all");
        return count;
    }

    /// How many of them have the glow, and whether it can be seen: "1 outline, visible True".
    [TestHook("FocusFollowedPlayer.largeGlow")]
    private static string Glow()
    {
        List<KyOutline> outlines = Built.Where(p => p != null).Select(p => p.GetComponent<KyOutline>())
            .Where(o => o != null).ToList();
        string text = $"{outlines.Count} outline, visible {outlines.Any(o => o.Visible)}";
        ModLog.Info("LargeCrowd: " + text);
        return text;
    }

    /// Takes them away again. Expected outcome: "cleared N".
    [TestHook("FocusFollowedPlayer.largeClear")]
    private static string Clear()
    {
        List<Player> left = Built.Where(p => p != null).ToList();
        foreach (Player other in left)
        {
            other.GetComponent<ZNetView>().ClaimOwnership();
            ZNetScene.instance.Destroy(other.gameObject);
        }

        Built.Clear();
        ModLog.Info($"LargeCrowd: cleared {left.Count} other player(s)");
        return "cleared " + left.Count;
    }

    /// Measures the frame time for some seconds. Ask "FocusFollowedPlayer.largeFrame" afterwards. Expected outcome:
    /// "watching".
    [TestHook("FocusFollowedPlayer.largeWatch")]
    private static string Watch(int seconds)
    {
        Player.m_localPlayer.StartCoroutine(WatchFrames(seconds));
        ModLog.Verbose($"LargeCrowd.Watch: {seconds} s");
        return "watching";
    }

    /// The mean and the longest frame of the last watch, with the name of the phase for the log.
    [TestHook("FocusFollowedPlayer.largeFrame")]
    private static string Frame(string phase)
    {
        string text = Frames.Count == 0
            ? "no frames"
            : string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.00} ms per frame, longest {2:0.0} ms", phase,
                Frames.Average(), Frames.Max());
        ModLog.Info("LargeCrowd result, " + text);
        return text;
    }

    private static IEnumerator WatchFrames(int seconds)
    {
        Frames.Clear();
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end)
        {
            yield return null;
            Frames.Add(Time.unscaledDeltaTime * MillisecondsPerSecond);
        }

        ModLog.Verbose($"LargeCrowd.WatchFrames: {Frames.Count} frames");
    }
}
