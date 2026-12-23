using System;
using System.Collections.Generic;
using System.Linq;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Core;
using FocusFollowedPlayer.Features.Notifications.Domain;
using FocusFollowedPlayer.Gui;
using KydlCore.Common;

namespace FocusFollowedPlayer.Portals;

/// <summary>
///     Tells the other players (who have this mod) which portal I took, and remembers which portal each other player
///     took until I take a portal with the same name.
/// </summary>
public static class PortalTracker
{
    private const string RpcName = "FocusFollowedPlayer_PortalUsed";

    // player name -> the portal they took
    private static readonly Dictionary<string, string> Pending = new();

    /// <summary>The message about a used portal, once per world.</summary>
    public static void Register()
    {
        ZRoutedRpc.instance.Register<string>(RpcName, RPC_PortalUsed);
        ModLog.Verbose($"PortalTracker.Register: {RpcName}");
    }

    /// <summary>The name as it is shown; a portal without a name says so.</summary>
    public static string Display(string portal)
    {
        string display = string.IsNullOrEmpty(portal) ? Loc.T("focusfollowedplayer_portal_unnamed") : portal;
        ModLog.Verbose($"PortalTracker.Display: returns {display}");
        return display;
    }

    /// <summary>The first part of the notification; the portal's name follows it.</summary>
    public static string LinePrefix(string playerName)
    {
        string prefix = Loc.T("focusfollowedplayer_portal_line", playerName);
        ModLog.Verbose($"PortalTracker.LinePrefix: returns {prefix}");
        return prefix;
    }

    /// <summary>The portal that player took, while I have not used one of that name.</summary>
    public static bool TryGetPending(string playerName, out string portal)
    {
        portal = null;
        bool known = !string.IsNullOrEmpty(playerName) && Pending.TryGetValue(playerName, out portal);
        ModLog.Verbose($"PortalTracker.TryGetPending: returns {known} for '{playerName}' ({portal})");
        return known;
    }

    /// <summary>The world was left: nothing of it is remembered.</summary>
    public static void Clear()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("PortalTracker.Clear", RuleLog.StatusSeconds, $"PortalTracker.Clear: {Pending.Count} name(s)");
        }

        Pending.Clear();
    }

    /// <summary>
    ///     This player went through a portal: players who took the same one are found, and the others are told, when
    ///     this player allows being followed.
    /// </summary>
    public static void OnLocalPortalUsed(string portal)
    {
        string name = PortalName.Clean(portal);
        List<string> found = Pending.Where(pair => PortalName.Same(pair.Value, name)).Select(pair => pair.Key).ToList();
        found.ForEach(player => Pending.Remove(player));
        bool tell = ModSettings.Active && ModSettings.AllowFollowAndShare.Value && ZRoutedRpc.instance != null;
        ModLog.Verbose($"PortalTracker.OnLocalPortalUsed: '{name}', {found.Count} player(s) found, others told={tell}");
        if (tell)
        {
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, RpcName, name);
        }
    }

    // another player took a portal (runs in every game)
    private static void RPC_PortalUsed(long sender, string portal)
    {
        try
        {
            // a sender 0 would be every player without a character
            string player = ZNet.instance == null || sender == 0L
                ? null
                : ZNet.instance.GetPlayerList().Where(info => info.m_characterID.UserID == sender)
                    .Select(info => info.m_name).FirstOrDefault();
            Player me = Player.m_localPlayer;
            bool other = ModSettings.Active && !string.IsNullOrEmpty(player) && me != null &&
                         player != me.GetPlayerName();
            string name = PortalName.Clean(portal); // text from another game: never shown as received
            bool show = other && ModSettings.NotifyPortals.Value && player == ModSettings.FollowedPlayer.Value;
            ModLog.Verbose($"PortalTracker.RPC_PortalUsed: '{player}' ({sender}) took '{name}', " +
                           $"another player={other}, shown={show}");
            if (other)
            {
                Pending[player] = name;
            }

            if (show)
            {
                NotificationHud.Show(LinePrefix(player), Display(name));
            }
        }
        catch (Exception ex)
        {
            if (RareErrors.IsDue("PortalTracker.RPC_PortalUsed"))
            {
                ModLog.Error($"PortalTracker.RPC_PortalUsed: caught {ex.GetType().FullName}: {ex.Message}, " +
                             $"skipped this time {ex.StackTrace}");
            }
        }
    }
}
