using System;
using System.Collections.Generic;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Features.Notifications.Domain;
using FocusFollowedPlayer.Gui;
using UnityEngine;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Portals;

/// <summary>
/// Tells the other players (who have this mod) which portal I took, and remembers which portal each other player took
/// until I take a portal with the same name.
/// </summary>
public static class PortalTracker
{
    private const string RpcName = "FocusFollowedPlayer_PortalUsed";

    // player name -> name of the portal they took (kept until the local player uses a portal with the same name)
    private static readonly Dictionary<string, string> _pending = new();

    public static void Register()
    {
        if (RuleLog.IsOn()) ModLog.Every("PortalTracker.Register", RuleLog.StatusSeconds, $"PortalTracker.Register() " +
            $"- rpc {RpcName}, routed={(ZRoutedRpc.instance != null)}");
        ZRoutedRpc.instance.Register(RpcName, new Action<long, string>(RPC_PortalUsed));
        FFLog.Verbose("PortalTracker: RPC '" + RpcName + "' registered");
    }

    /// <summary>The name as it is shown; a portal without a name says so.</summary>
    public static string Display(string portal)
    {
        string display = string.IsNullOrEmpty(portal) ? Loc.T("focusfollowedplayer_portal_unnamed") : portal;
        ModLog.Verbose($"PortalTracker.Display: returns {display}");
        return display;
    }

    /// <summary>Notification: "Followed player {player_name} used portal " + bold "{portal_name}".</summary>
    public static string LinePrefix(string playerName)
    {
        if (RuleLog.IsOn()) ModLog.Every("PortalTracker.LinePrefix", RuleLog.StatusSeconds, $"PortalTracker.LinePrefi" +
            $"x(playerName={playerName})");
        var linePrefix = Loc.T("focusfollowedplayer_portal_line", playerName);
        if (RuleLog.IsOn()) ModLog.Every("PortalTracker.LinePrefix:40", RuleLog.StatusSeconds, $"PortalTracker.LinePr" +
            $"efix: returns {linePrefix}");
        return linePrefix;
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
        if (string.IsNullOrEmpty(playerName))
        {
            if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.TryGetPending: returns false - inputs " +
                $"(playerName={playerName})");
            return false;
        }
        var getValue = _pending.TryGetValue(playerName, out portal);
        if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.TryGetPending: returns {getValue}");
        return getValue;
    }

    public static void Clear()
    {
        if (RuleLog.IsOn()) ModLog.Every("PortalTracker.Clear", RuleLog.StatusSeconds, $"PortalTracker.Clear() - " +
            $"pending={_pending.Count}");
        if (_pending.Count > 0) _pending.Clear();
    }

    // ---- the LOCAL player took a portal (called from the Harmony patch) ----
    public static void OnLocalPortalUsed(string portal)
    {
        if (RuleLog.IsOn()) ModLog.Every("PortalTracker.OnLocalPortalUsed", RuleLog.StatusSeconds, $"PortalTracker.On" +
            $"LocalPortalUsed(portal={portal})");
        portal = PortalName.Clean(portal);
        FFLog.Verbose("PortalTracker: local player took portal '" + portal + "'");

        // I used the same portal as somebody I am looking for -> that info is done
        var done = new List<string>();
        foreach (var kv in _pending)
            if (PortalName.Same(kv.Value, portal)) done.Add(kv.Key);
        foreach (var name in done)
        {
            _pending.Remove(name);
            FFLog.Verbose("PortalTracker: '" + name + "' portal info cleared (I used the same portal)");
        }

        // tell the others (only if I allow being followed)
        if (!ModSettings.Active || !ModSettings.AllowFollowAndShare.Value)
        {
            if (RuleLog.IsOn()) ModLog.Every("PortalTracker.OnLocalPortalUsed:116", RuleLog.StatusSeconds, $"PortalTr" +
                $"acker.OnLocalPortalUsed: returns - inputs (portal={portal})");
            return;
        }
        var rpc = ZRoutedRpc.instance;
        if (rpc == null)
        {
            if (RuleLog.IsOn()) ModLog.Every("PortalTracker.OnLocalPortalUsed:118", RuleLog.StatusSeconds, $"PortalTr" +
                $"acker.OnLocalPortalUsed: returns - inputs (portal={portal})");
            return;
        }
        rpc.InvokeRoutedRPC(ZRoutedRpc.Everybody, RpcName, new object[] { portal });
    }

    // ---- another player took a portal (runs on every client) ----
    private static void RPC_PortalUsed(long sender, string portal)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.RPC_PortalUsed(sender={sender}, portal={portal})");
        try
        {
            if (!ModSettings.Active)
            {
                if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.RPC_PortalUsed: returns - inputs " +
                    $"(sender={sender}, portal={portal})");
                return;
            }

            var znet = ZNet.instance;
            // sender 0 would match any player without a character ID
            if (znet == null || sender == 0L)
            {
                if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.RPC_PortalUsed: returns - inputs " +
                    $"(sender={sender}, portal={portal})");
                return;
            }

            string name = null;
            foreach (var info in znet.GetPlayerList())
            {
                if (info.m_characterID.UserID != sender) continue;
                name = info.m_name;
                break;
            }
            if (string.IsNullOrEmpty(name))
            {
                if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.RPC_PortalUsed: returns - inputs " +
                    $"(sender={sender}, portal={portal})");
                return;
            }

            var me = Player.m_localPlayer;
            // my own broadcast coming back
            if (me == null || name == me.GetPlayerName())
            {
                if (RuleLog.IsOn()) ModLog.Verbose($"PortalTracker.RPC_PortalUsed: returns - inputs " +
                    $"(sender={sender}, portal={portal})");
                return;
            }

            portal = PortalName.Clean(portal);   // text from another client: never shown as received
            _pending[name] = portal;
            FFLog.Verbose("PortalTracker: '" + name + "' took portal '" + portal + "'");

            if (ModSettings.NotifyPortals.Value && name == (ModSettings.FollowedPlayer.Value ?? ""))
                ShowLine(name, portal);
        }
        catch (Exception ex)
        {
            if (RuleLog.IsOn()) ModLog.Every("PortalTracker.catch:152", RuleLog.StatusSeconds, $"PortalTracker: " +
                $"caught {ex.GetType().FullName}: {ex.Message} - the step is skipped this time and tried again later");
            FFLog.Error("PortalTracker.RPC_PortalUsed failed", ex);
        }
    }
}
