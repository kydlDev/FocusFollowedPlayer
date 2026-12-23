using System;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using HarmonyLib;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer;

/// <summary>
/// Asks the followed player's client (needs this mod too) to turn map position sharing ON.
/// </summary>
public static class PublicPositionSync
{
    private const string RpcName = "FocusFollowedPlayer_Follow";
    private const string DeniedRpcName = "FocusFollowedPlayer_FollowDenied";
    private const float Interval = 5f;

    // Followed side: map sharing that THIS mod turned on is given back when nobody follows any more. Followers ping
    // every Interval seconds; after RestoreAfter seconds without a ping they have stopped.
    private const float RestoreAfter = 20f;
    private static bool _weTurnedSharingOn;
    private static float _lastFollowPing;

    private static float _next;

    public static void Register()
    {
        if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.Register", RuleLog.StatusSeconds, $"PublicPositionSync.R" +
            $"egister() - rpc {RpcName} / {DeniedRpcName}, routed={(ZRoutedRpc.instance != null)}");
        ZRoutedRpc.instance.Register(RpcName, new Action<long, bool>(RPC_Follow));
        ZRoutedRpc.instance.Register(DeniedRpcName, new Action<long>(RPC_Denied));
        Portals.PortalTracker.Register();
        FFLog.Verbose("PublicPositionSync: RPC '" + RpcName + "' registered");
    }

    // runs on the FOLLOWED player's client
    private static void RPC_Follow(long sender, bool wantPublic)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PublicPositionSync.RPC_Follow(sender={sender}, wantPublic={wantPublic})");
        try
        {
            FFLog.Verbose("PublicPositionSync: follow request from sender " + sender + " " +
                "(wantPublic=" + wantPublic + ")");

            // switched off by the server admin
            if (!ModSettings.ModActive)
            {
                if (RuleLog.IsOn()) ModLog.Verbose($"PublicPositionSync.RPC_Follow: returns - inputs " +
                    $"(sender={sender}, wantPublic={wantPublic})");
                return;
            }

            // refused when the player does not allow it, or has the whole mod switched off (General > Enabled)
            if (!ModSettings.Enabled.Value || !ModSettings.AllowFollowAndShare.Value)
            {
                FFLog.Verbose("PublicPositionSync: refused (Enabled=" + ModSettings.Enabled.Value + ", " +
                    "AllowFollowAndShare=" +
                    ModSettings.AllowFollowAndShare.Value + ") -> telling the follower");
                var rpc = ZRoutedRpc.instance;
                if (rpc != null) rpc.InvokeRoutedRPC(sender, DeniedRpcName, new object[0]);
                if (RuleLog.IsOn()) ModLog.Verbose($"PublicPositionSync.RPC_Follow: returns - inputs " +
                    $"(sender={sender}, wantPublic={wantPublic})");
                return;
            }

            // every accepted ping (also the ones that only ask "still following?") keeps the sharing we turned on
            if (_weTurnedSharingOn) _lastFollowPing = UnityEngine.Time.time;

            if (!wantPublic)
            {
                if (RuleLog.IsOn()) ModLog.Verbose($"PublicPositionSync.RPC_Follow: returns - inputs " +
                    $"(sender={sender}, wantPublic={wantPublic})");
                return;
            }

            var znet = ZNet.instance;
            if (znet == null)
            {
                FFLog.Warn("PublicPositionSync: RPC received but ZNet.instance is null");
                if (RuleLog.IsOn()) ModLog.Verbose($"PublicPositionSync.RPC_Follow: returns - inputs " +
                    $"(sender={sender}, wantPublic={wantPublic})");
                return;
            }
            if (znet.IsReferencePositionPublic())
            {
                FFLog.Verbose("PublicPositionSync: position already public, nothing to do");
                if (RuleLog.IsOn()) ModLog.Verbose($"PublicPositionSync.RPC_Follow: returns - inputs " +
                    $"(sender={sender}, wantPublic={wantPublic})");
                return;
            }

            znet.SetPublicReferencePosition(true);
            _weTurnedSharingOn = true;
            _lastFollowPing = UnityEngine.Time.time;
            FFLog.Verbose("PublicPositionSync: map position sharing turned ON on request of " + sender);
            FollowManager.Notify(Loc.T("focusfollowedplayer_share_on"));
        }
        catch (Exception ex)
        {
            if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.catch:79", RuleLog.StatusSeconds, $"PublicPositionSy" +
                $"nc: caught {ex.GetType().FullName}: {ex.Message} - the step is skipped this time and tried again " +
                    $"later");
            FFLog.Error("PublicPositionSync.RPC_Follow failed", ex);
        }
    }

    // runs on the FOLLOWING player's client: the followed player does not allow it
    private static void RPC_Denied(long sender)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PublicPositionSync.RPC_Denied(sender={sender})");
        try
        {
            var znet = ZNet.instance;
            // sender 0 would match any player without a character ID
            if (znet == null || sender == 0L)
            {
                if (RuleLog.IsOn()) ModLog.Verbose($"PublicPositionSync.RPC_Denied: returns - inputs " +
                    $"(sender={sender})");
                return;
            }
            foreach (var info in znet.GetPlayerList())
            {
                if (info.m_characterID.UserID != sender) continue;
                FollowManager.MarkDenied(info.m_name);
                if (RuleLog.IsOn()) ModLog.Verbose($"PublicPositionSync.RPC_Denied: returns - inputs " +
                    $"(sender={sender})");
                return;
            }
            FFLog.Verbose("PublicPositionSync: denial from unknown sender " + sender);
        }
        catch (Exception ex)
        {
            if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.catch:102", RuleLog.StatusSeconds, $"PublicPositionS" +
                $"ync: caught {ex.GetType().FullName}: {ex.Message} - the step is skipped this time and tried again " +
                    $"later");
            FFLog.Error("PublicPositionSync.RPC_Denied failed", ex);
        }
    }

    // runs on the FOLLOWED player's client (every frame, cheap): gives map sharing back once nobody follows
    public static void TickFollowed()
    {
        if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.TickFollowed", RuleLog.StatusSeconds, $"PublicPositionSy" +
            $"nc.TickFollowed() - we turned sharing on={_weTurnedSharingOn}, last follow " +
                $"ping {UnityEngine.Time.time - _lastFollowPing:0.0} s ago");
        if (!_weTurnedSharingOn)
        {
            if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.TickFollowed:111", RuleLog.StatusSeconds, $"PublicPo" +
                $"sitionSync.TickFollowed: returns - when !_weTurnedSharingOn: " +
                    $"_weTurnedSharingOn={(_weTurnedSharingOn)}");
            return;
        }
        try
        {
            var znet = ZNet.instance;
            // left the world
            if (znet == null)
            {
                _weTurnedSharingOn = false;
                if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.TickFollowed:115", RuleLog.StatusSeconds, $"Publ" +
                    $"icPositionSync.TickFollowed: returns - when znet == null: znet={(znet)}");
                return;
            }
            // the player switched it off themselves
            if (!znet.IsReferencePositionPublic())
            {
                _weTurnedSharingOn = false;
                if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.TickFollowed:116", RuleLog.StatusSeconds, $"Publ" +
                    $"icPositionSync.TickFollowed: returns - the player already turned map sharing OFF himself " +
                        $"(public={znet.IsReferencePositionPublic()})");
                return;
            }

            // a follower that is gone, or a player who now refuses to be followed / switched the mod off
            bool allowed = ModSettings.Active && ModSettings.AllowFollowAndShare.Value;
            if (allowed && UnityEngine.Time.time - _lastFollowPing <= RestoreAfter)
            {
                if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.TickFollowed:120", RuleLog.StatusSeconds, $"Publ" +
                    $"icPositionSync.TickFollowed: returns - when allowed && UnityEngine.Time.time - _lastFollowPing " +
                        $"<= RestoreAfter: allowed={(allowed)}, UnityEngine.Time.time={(UnityEngine.Time.time)}, " +
                            $"_lastFollowPing={(_lastFollowPing)}, RestoreAfter={(RestoreAfter)}");
                return;
            }

            _weTurnedSharingOn = false;
            znet.SetPublicReferencePosition(false);
            FFLog.Verbose("PublicPositionSync: nobody follows any more (or not allowed), map position sharing turned " +
                "OFF again");
            FollowManager.Notify(Loc.T("focusfollowedplayer_share_off"));
        }
        catch (Exception ex)
        {
            if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.catch:129", RuleLog.StatusSeconds, $"PublicPositionS" +
                $"ync: caught {ex.GetType().FullName}: {ex.Message} - the step is skipped this time and tried again " +
                    $"later");
            _weTurnedSharingOn = false;
            FFLog.ErrorThrottled("PublicPositionSync.TickFollowed", "PublicPositionSync.TickFollowed failed", ex);
        }
    }

    // runs on the FOLLOWING player's client
    public static void Tick()
    {
        if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.Tick", RuleLog.StatusSeconds, $"PublicPositionSync.Tick(" +
            $") - active={ModSettings.Active}, next in {_next - UnityEngine.Time.time:0.0} s");
        // server switch OFF or General > Enabled OFF: no follow requests
        if (!ModSettings.Active)
        {
            if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.Tick:138", RuleLog.StatusSeconds, $"PublicPositionSy" +
                $"nc.Tick: returns - when !ModSettings.Active: ModSettings.Active={(ModSettings.Active)}");
            return;
        }
        if (UnityEngine.Time.time < _next)
        {
            if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.Tick:139", RuleLog.StatusSeconds, $"PublicPositionSy" +
                $"nc.Tick: returns - when UnityEngine.Time.time < _next: " +
                    $"UnityEngine.Time.time={(UnityEngine.Time.time)}, _next={(_next)}");
            return;
        }
        _next = UnityEngine.Time.time + Interval;

        var name = ModSettings.FollowedPlayer.Value;
        var znet = ZNet.instance;
        var rpc = ZRoutedRpc.instance;
        if (string.IsNullOrEmpty(name) || znet == null || rpc == null || Player.m_localPlayer == null)
        {
            FFLog.Every("pps-skip", 30f, "PublicPositionSync.Tick: skipped (followed='" + name + "', znet=" +
                (znet != null) + ", rpc=" + (rpc != null) + ", localPlayer=" + (Player.m_localPlayer != null) + ")");
            if (RuleLog.IsOn()) ModLog.Every("PublicPositionSync.Tick:149", RuleLog.StatusSeconds, $"PublicPositionSy" +
                $"nc.Tick: returns - skipped: followed='{name}', znet={(znet != null)}, rpc={(rpc != null)}, " +
                    $"localPlayer={(Player.m_localPlayer != null)}");
            return;
        }

        bool found = false;
        foreach (var info in znet.GetPlayerList())
        {
            if (info.m_name != name) continue;
            found = true;

            // A player without a character ID yet (loading screen, dead, ...) has UserID 0, which is
            // ZRoutedRpc.Everybody. Sending then would broadcast the follow request to every client.
            if (info.m_characterID.UserID == 0L)
            {
                FFLog.Every("pps-noid", 30f, "PublicPositionSync.Tick: '" + name + "' has no character ID yet, not " +
                    "pinging");
                break;
            }

            // always ping: the other side answers "denied" if it does not allow being followed; wantPublic asks it to
            // also turn map sharing ON (only needed while it is private)
            bool wantPublic = ModSettings.ForcePublicPosition.Value && !info.m_publicPosition;
            FFLog.Every("pps-send", 30f, "PublicPositionSync.Tick: ping '" + name + "' " +
                "(user " + info.m_characterID.UserID + ", wantPublic=" + wantPublic + ")");
            rpc.InvokeRoutedRPC(info.m_characterID.UserID, RpcName, new object[] { wantPublic });
            break;
        }

        if (!found)
            FFLog.Every("pps-notfound", 30f, "PublicPositionSync.Tick: followed player '" + name + "' not in server " +
                "player list");
    }
}
