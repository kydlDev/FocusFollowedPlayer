// PublicPositionSync.cs - Asks the followed player's game (it needs this mod too) to turn map position sharing ...

using System;
using System.Linq;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Core;
using FocusFollowedPlayer.Portals;
using KydlCore.Common;
using UnityEngine;

namespace FocusFollowedPlayer;

/// <summary>
///     Asks the followed player's game (it needs this mod too) to turn map position sharing on, and gives it back there
///     when nobody follows any more.
/// </summary>
public static class PublicPositionSync
{
    private const string RpcName = "FocusFollowedPlayer_Follow";
    private const string DeniedRpcName = "FocusFollowedPlayer_FollowDenied";
    private const float PingSeconds = 5f;

    // followers ping every PingSeconds; after this time without a ping they have stopped
    private const float RestoreAfterSeconds = 20f;
    private static bool _weTurnedSharingOn;
    private static float _lastPing;
    private static float _nextPing;

    /// <summary>The messages of this class and of the portals, once per world.</summary>
    public static void Register()
    {
        ZRoutedRpc.instance.Register<bool>(RpcName, RPC_Follow);
        ZRoutedRpc.instance.Register(DeniedRpcName, RPC_Denied);
        PortalTracker.Register();
        ModLog.Verbose($"PublicPositionSync.Register: {RpcName}, {DeniedRpcName}");
    }

    // on the FOLLOWED player's side
    private static void RPC_Follow(long sender, bool wantPublic)
    {
        try
        {
            bool allowed = ModSettings.Enabled.Value && ModSettings.AllowFollowAndShare.Value;
            ModLog.Verbose($"PublicPositionSync.RPC_Follow: from {sender}, wants sharing={wantPublic}, " +
                           $"allowed={allowed}, on for everyone={ModSettings.ModActive}, " +
                           $"we share={_weTurnedSharingOn}");
            if (ModSettings.ModActive && !allowed)
            {
                ZRoutedRpc.instance.InvokeRoutedRPC(sender, DeniedRpcName);
            }
            else if (ModSettings.ModActive)
            {
                // every ping keeps the sharing we turned on, also the ones that only ask "still following?"
                _lastPing = Time.time;
                if (wantPublic && !ZNet.instance.IsReferencePositionPublic())
                {
                    ZNet.instance.SetPublicReferencePosition(true);
                    _weTurnedSharingOn = true;
                    FollowManager.Notify(Loc.T("focusfollowedplayer_share_on"));
                }
            }
            else
            {
                // switched off by the server admin: no answer
            }
        }
        catch (Exception ex)
        {
            if (RareErrors.IsDue("PublicPositionSync.RPC_Follow"))
            {
                ModLog.Error($"PublicPositionSync.RPC_Follow: caught {ex.GetType().FullName}: {ex.Message}, " +
                             $"skipped this time {ex.StackTrace}");
            }
        }
    }

    // on the FOLLOWING player's side: the followed player does not allow it
    private static void RPC_Denied(long sender)
    {
        try
        {
            string name = FollowManager.NameOfSender(sender);
            ModLog.Verbose($"PublicPositionSync.RPC_Denied: from {sender} ('{name}')");
            FollowManager.MarkDenied(name);
        }
        catch (Exception ex)
        {
            if (RareErrors.IsDue("PublicPositionSync.RPC_Denied"))
            {
                ModLog.Error($"PublicPositionSync.RPC_Denied: caught {ex.GetType().FullName}: {ex.Message}, " +
                             $"skipped this time {ex.StackTrace}");
            }
        }
    }

    /// <summary>
    ///     On the followed player's side, every frame: gives map sharing back once nobody follows, or when this player
    ///     does not allow it any more.
    /// </summary>
    public static void TickFollowed()
    {
        // a follower who is gone, or a player who now refuses to be followed or switched the mod off
        bool allowed = ModSettings.Active && ModSettings.AllowFollowAndShare.Value;
        bool followed = Time.time - _lastPing < RestoreAfterSeconds;
        if (_weTurnedSharingOn && (ZNet.instance == null || !ZNet.instance.IsReferencePositionPublic()))
        {
            _weTurnedSharingOn = false; // the world was left, or the player switched it off
        }
        else if (_weTurnedSharingOn && !(allowed && followed))
        {
            _weTurnedSharingOn = false;
            ZNet.instance.SetPublicReferencePosition(false);
            FollowManager.Notify(Loc.T("focusfollowedplayer_share_off"));
        }
        else
        {
            // nothing to give back now
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PublicPositionSync.TickFollowed", RuleLog.StatusSeconds,
                $"PublicPositionSync.TickFollowed: we share={_weTurnedSharingOn}, allowed={allowed}");
        }
    }

    /// <summary>On the following player's side: a ping to the followed player every few seconds.</summary>
    public static void Tick()
    {
        string name = ModSettings.FollowedPlayer.Value;
        bool inWorld = ZNet.instance != null && ZRoutedRpc.instance != null && Player.m_localPlayer != null;
        bool ready = inWorld && ModSettings.Active && !string.IsNullOrEmpty(name);
        if (ready && Time.time >= _nextPing)
        {
            _nextPing = Time.time + PingSeconds;
            Ping(name);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PublicPositionSync.Tick", RuleLog.StatusSeconds,
                $"PublicPositionSync.Tick: following '{name}', ready={ready}");
        }
    }

    private static void Ping(string name)
    {
        // A player without a character yet (loading, dead) has the user 0, and 0 means "everybody" for the game's
        // messages: that player is not asked now.
        foreach (ZNet.PlayerInfo info in ZNet.instance.GetPlayerList()
                     .Where(info => info.m_name == name && info.m_characterID.UserID != 0L).Take(1))
        {
            // always a ping (the answer may be "denied"); sharing is only asked for while it is off
            bool wantPublic = ModSettings.ForcePublicPosition.Value && !info.m_publicPosition;
            ZRoutedRpc.instance.InvokeRoutedRPC(info.m_characterID.UserID, RpcName, wantPublic);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("PublicPositionSync.Ping", RuleLog.StatusSeconds, $"PublicPositionSync.Ping: '{name}'");
        }
    }
}
