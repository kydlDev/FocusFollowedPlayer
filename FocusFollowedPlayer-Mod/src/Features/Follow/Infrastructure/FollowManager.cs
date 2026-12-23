using System.Collections.Generic;
using System.Linq;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Core;
using KydlCore.Common;
using UnityEngine;

namespace FocusFollowedPlayer;

// kydl:read-only-observer - this file only READS players (name, position, health bar) to choose what to show; it never
// moves, commands or spawns a creature, so FlightRecorder.Track is not needed (PROJECT_RULES 28).

/// <summary>Who is followed, what is known about the other players, and whose health bar is hidden.</summary>
public static class FollowManager
{
    // ShouldHide runs for every character in every frame: the followed player is looked up at most twice a second
    private const float OnlineCheckInterval = 0.5f;
    private const float DeniedShowSeconds = 60f;

    // players who answered "I do not allow being followed", with the time of the answer
    private static readonly Dictionary<string, float> Denied = new();
    private static string _onlineName;
    private static bool _online;
    private static float _nextOnlineCheck;

    /// <summary>
    ///     Is the health bar of this character hidden? Only bars of other players, and only while the followed player
    ///     is online: the followed name is saved in the config, and with nobody to focus on every bar stays.
    /// </summary>
    public static bool ShouldHide(Character c)
    {
        bool hide = false;
        if (ModSettings.Active && !ModSettings.ShowHealthOfAllPlayers.Value)
        {
            string followed = ModSettings.FollowedPlayer.Value;
            var player = c as Player;
            hide = !string.IsNullOrEmpty(followed) && player != null && player != Player.m_localPlayer &&
                   IsFollowedOnline(followed) && player.GetPlayerName() != followed;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("FollowManager.ShouldHide", RuleLog.StatusSeconds,
                $"FollowManager.ShouldHide: returns {hide} for {c}, following '{ModSettings.FollowedPlayer.Value}'");
        }

        return hide;
    }

    private static bool IsFollowedOnline(string name)
    {
        float now = Time.unscaledTime;
        if (name != _onlineName || now >= _nextOnlineCheck)
        {
            _onlineName = name;
            _nextOnlineCheck = now + OnlineCheckInterval;
            _online = GetStatus(name).Online;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("FollowManager.IsFollowedOnline", RuleLog.StatusSeconds,
                $"FollowManager.IsFollowedOnline: returns {_online} for '{name}'");
        }

        return _online;
    }

    /// <summary>
    ///     Every other player on the server (its list), or the ones loaded nearby when the list is empty.
    /// </summary>
    public static List<string> GetOtherPlayerNames()
    {
        string me = Player.m_localPlayer != null ? Player.m_localPlayer.GetPlayerName() : "";
        ZNet net = ZNet.instance;
        IEnumerable<string> listed = net != null ? net.GetPlayerList().Select(info => info.m_name) : new string[0];
        var names = listed.Where(name => !string.IsNullOrEmpty(name) && name != me).ToList();
        bool nearby = names.Count == 0;
        if (nearby)
        {
            names = Player.GetAllPlayers().Where(p => p != null && p != Player.m_localPlayer)
                .Select(p => p.GetPlayerName()).ToList();
        }

        var sorted = names.Distinct().OrderBy(name => name).ToList();
        if (RuleLog.IsOn())
        {
            ModLog.Every("FollowManager.GetOtherPlayerNames", RuleLog.StatusSeconds,
                $"FollowManager.GetOtherPlayerNames: returns {sorted.Count} name(s), only nearby ones={nearby}");
        }

        return sorted;
    }

    /// <summary>That player does not allow being followed: told to this player, and following them ends.</summary>
    public static void MarkDenied(string name)
    {
        ModLog.Verbose($"FollowManager.MarkDenied: '{name}', followed now '{ModSettings.FollowedPlayer.Value}'");
        if (!string.IsNullOrEmpty(name))
        {
            Denied[name] = Time.time;
            if (ModSettings.FollowedPlayer.Value == name)
            {
                SetFollowed("");
            }

            ModSettings.SaveAll();
            Notify(Loc.T("focusfollowedplayer_denied", name));
        }
    }

    /// <summary>Did that player refuse in the last minute?</summary>
    public static bool IsDenied(string name)
    {
        bool denied = Denied.TryGetValue(name, out float since) && Time.time - since <= DeniedShowSeconds;
        if (!denied)
        {
            Denied.Remove(name);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("FollowManager.IsDenied", RuleLog.StatusSeconds,
                $"FollowManager.IsDenied: returns {denied} for '{name}'");
        }

        return denied;
    }

    /// <summary>Online or not, and the best known position: the loaded player first, then the map position.</summary>
    public static PlayerStatus GetStatus(string name)
    {
        var status = new PlayerStatus { Denied = IsDenied(name) };
        Player local = Player.m_localPlayer;
        Player loaded = Player.GetAllPlayers()
            .FirstOrDefault(p => p != null && p != local && p.GetPlayerName() == name);
        if (loaded != null)
        {
            status.Online = true;
            status.See(PositionSource.Nearby, loaded.transform.position);
        }
        else if (ZNet.instance != null)
        {
            foreach (ZNet.PlayerInfo info in ZNet.instance.GetPlayerList().Where(info => info.m_name == name).Take(1))
            {
                status.Online = true;
                if (info.m_publicPosition)
                {
                    status.See(PositionSource.Map, info.m_position);
                }
            }
        }
        else
        {
            // no world: nobody is online
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("FollowManager.GetStatus", RuleLog.StatusSeconds,
                $"FollowManager.GetStatus: returns {status} for '{name}'");
        }

        return status;
    }

    /// <summary>
    ///     Follows that player ("" = nobody). Refused with a message while the mod is off for this player.
    /// </summary>
    public static void SetFollowed(string name)
    {
        // stopping is always allowed
        bool refused = !string.IsNullOrEmpty(name) && !ModSettings.Active;
        ModLog.Verbose($"FollowManager.SetFollowed: '{ModSettings.FollowedPlayer.Value}' -> '{name}', " +
                       $"refused={refused}, on for everyone={ModSettings.ModActive}, on for " +
                       $"me={ModSettings.Enabled.Value}");
        if (refused)
        {
            Notify(Loc.T(ModSettings.ModActive ? "focusfollowedplayer_off_self" : "focusfollowedplayer_off_admin"));
        }
        else
        {
            ModSettings.FollowedPlayer.Value = name ?? "";
        }
    }

    /// <summary>A short message in the top left corner, while there is a player to read it.</summary>
    public static void Notify(string msg)
    {
        Player player = Player.m_localPlayer;
        ModLog.Verbose($"FollowManager.Notify: '{msg}', shown={player != null}");
        if (player != null)
        {
            player.Message(MessageHud.MessageType.TopLeft, msg);
        }
    }
}
