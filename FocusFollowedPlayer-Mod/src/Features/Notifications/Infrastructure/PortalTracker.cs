using System;
using System.Collections.Generic;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Gui;
using UnityEngine;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Portals;

/// <summary>
/// Tells the other players (who have this mod) which portal I took, and remembers which portal each
/// other player took until I take a portal with the same name.
/// </summary>
public static class PortalTracker
{
    private const string RpcName = "FocusFollowedPlayer_PortalUsed";

    // player name -> name of the portal they took (kept until the local player uses a portal with the same name)
    private static readonly Dictionary<string, string> _pending = new();

    public static void Register()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.Register", 2d)) ModLog.Every("PortalTracker.Register", 2d, $"PortalTracker.Register() - rpc {RpcName}, routed={(ZRoutedRpc.instance != null)}");
        ZRoutedRpc.instance.Register(RpcName, new Action<long, string>(RPC_PortalUsed));
        FFLog.Verbose("PortalTracker: RPC '" + RpcName + "' registered");
    }

    public static string Display(string portal)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.Display(portal={portal})");
        { var returnedAt33 = string.IsNullOrEmpty(portal) ? " (unnamed portal) " : " " + portal; if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.Display: returns {returnedAt33} (line 33)"); return returnedAt33; }
    }

    /// <summary>Notification: "Followed player {player_name} used portal " + bold "{portal_name}".</summary>
    public static string LinePrefix(string playerName)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.LinePrefix", 2d)) ModLog.Every("PortalTracker.LinePrefix", 2d, $"PortalTracker.LinePrefix(playerName={playerName})");
        { var returnedAt40 = "Followed player " + playerName + " used portal "; if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.LinePrefix:40", 2d)) ModLog.Every("PortalTracker.LinePrefix:40", 2d, $"PortalTracker.LinePrefix: returns {returnedAt40} (line 40)"); return returnedAt40; }
    }

    private static void ShowLine(string playerName, string portal)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.ShowLine(playerName={playerName}, portal={portal})");
        NotificationHud.Show(LinePrefix(playerName), Display(portal));
    }

    public static bool TryGetPending(string playerName, out string portal)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.TryGetPending(playerName={playerName})");
        portal = null;
        if (string.IsNullOrEmpty(playerName)) { if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.TryGetPending: returns false (line 53) - inputs (playerName={playerName})"); return false; }
        { var returnedAt54 = _pending.TryGetValue(playerName, out portal); if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.TryGetPending: returns {returnedAt54} (line 54)"); return returnedAt54; }
    }

    public static void Clear()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.Clear", 2d)) ModLog.Every("PortalTracker.Clear", 2d, $"PortalTracker.Clear() - pending={_pending.Count}");
        if (_pending.Count > 0) _pending.Clear();
    }

    // ---- sanitising ----

    private const int MaxPortalNameLength = 64;
    // Hard cap applied BEFORE the tag regex: a modified client could send a huge string. Generous, so a normal
    // name with a few rich-text tags around it is still cut at the visible 64 characters, not earlier.
    private const int MaxRawLength = 256;
    private static readonly System.Text.RegularExpressions.Regex RichTextTag =
        new("<[^>]*>", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// Portal names are shown in UI Toolkit labels (rich text on). Strips tags + control characters and caps the
    /// length. Used for the local portal name AND for names received from other players (never trust the sender).
    /// </summary>
    public static string Sanitize(string s)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.Sanitize", 2d)) ModLog.Every("PortalTracker.Sanitize", 2d, $"PortalTracker.Sanitize(s={s})");
        if (string.IsNullOrEmpty(s)) { if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.Sanitize:79", 2d)) ModLog.Every("PortalTracker.Sanitize:79", 2d, $"PortalTracker.Sanitize: returns \"\" (line 79) - inputs (s={s})"); return ""; }

        if (s.Length > MaxRawLength) s = s.Substring(0, MaxRawLength);
        s = RichTextTag.Replace(s, "");
        var sb = new System.Text.StringBuilder(s.Length);
        foreach (var ch in s)
            if (!char.IsControl(ch)) sb.Append(ch);

        s = sb.ToString().Trim();
        if (s.Length > MaxPortalNameLength) s = s.Substring(0, MaxPortalNameLength).TrimEnd();
        { var returnedAt89 = s; if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.Sanitize:89", 2d)) ModLog.Every("PortalTracker.Sanitize:89", 2d, $"PortalTracker.Sanitize: returns {returnedAt89} (line 89)"); return returnedAt89; }
    }

    private static bool SameName(string a, string b)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.SameName", 2d)) ModLog.Every("PortalTracker.SameName", 2d, $"PortalTracker.SameName(a={a}, b={b})");
        { var returnedAt95 = string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase); if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.SameName:95", 2d)) ModLog.Every("PortalTracker.SameName:95", 2d, $"PortalTracker.SameName: returns {returnedAt95} (line 95)"); return returnedAt95; }
    }

    // ---- the LOCAL player took a portal (called from the Harmony patch) ----
    public static void OnLocalPortalUsed(string portal)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.OnLocalPortalUsed", 2d)) ModLog.Every("PortalTracker.OnLocalPortalUsed", 2d, $"PortalTracker.OnLocalPortalUsed(portal={portal})");
        portal = Sanitize(portal);
        FFLog.Verbose("PortalTracker: local player took portal '" + portal + "'");

        // I used the same portal as somebody I am looking for -> that info is done
        var done = new List<string>();
        foreach (var kv in _pending)
            if (SameName(kv.Value, portal)) done.Add(kv.Key);
        foreach (var name in done)
        {
            _pending.Remove(name);
            FFLog.Verbose("PortalTracker: '" + name + "' portal info cleared (I used the same portal)");
        }

        // tell the others (only if I allow being followed)
        if (!ModSettings.Active || !ModSettings.AllowFollowAndShare.Value) { if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.OnLocalPortalUsed:116", 2d)) ModLog.Every("PortalTracker.OnLocalPortalUsed:116", 2d, $"PortalTracker.OnLocalPortalUsed: returns (line 116) - inputs (portal={portal})"); return; }
        var rpc = ZRoutedRpc.instance;
        if (rpc == null) { if (RuleLog.IsOn() && ModLog.IsDue("PortalTracker.OnLocalPortalUsed:118", 2d)) ModLog.Every("PortalTracker.OnLocalPortalUsed:118", 2d, $"PortalTracker.OnLocalPortalUsed: returns (line 118) - inputs (portal={portal})"); return; }
        rpc.InvokeRoutedRPC(ZRoutedRpc.Everybody, RpcName, new object[] { portal });
    }

    // ---- another player took a portal (runs on every client) ----
    private static void RPC_PortalUsed(long sender, string portal)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.RPC_PortalUsed(sender={sender}, portal={portal})");
        try
        {
            if (!ModSettings.Active) { if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.RPC_PortalUsed: returns (line 128) - inputs (sender={sender}, portal={portal})"); return; }

            var znet = ZNet.instance;
            if (znet == null || sender == 0L) { if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.RPC_PortalUsed: returns (line 131) - inputs (sender={sender}, portal={portal})"); return; }   // sender 0 would match any player without a character ID

            string name = null;
            foreach (var info in znet.GetPlayerList())
            {
                if (info.m_characterID.UserID != sender) continue;
                name = info.m_name;
                break;
            }
            if (string.IsNullOrEmpty(name)) { if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.RPC_PortalUsed: returns (line 140) - inputs (sender={sender}, portal={portal})"); return; }

            var me = Player.m_localPlayer;
            if (me == null || name == me.GetPlayerName()) { if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.RPC_PortalUsed: returns (line 143) - inputs (sender={sender}, portal={portal})"); return; }   // my own broadcast coming back

            portal = Sanitize(portal);   // text from another client: never shown as received
            _pending[name] = portal;
            FFLog.Verbose("PortalTracker: '" + name + "' took portal '" + portal + "'");

            if (ModSettings.NotifyPortals.Value && name == (ModSettings.FollowedPlayer.Value ?? ""))
                ShowLine(name, portal);
        }
        catch (Exception ex)
        {
            if (ModLog.IsDue("PortalTracker.catch:152", 5d)) ModLog.Every("PortalTracker.catch:152", 5d, $"PortalTracker: caught {ex.GetType().FullName}: {ex.Message} (line 152) - the step is skipped this time and tried again later");
            FFLog.Error("PortalTracker.RPC_PortalUsed failed", ex);
        }
    }
}
