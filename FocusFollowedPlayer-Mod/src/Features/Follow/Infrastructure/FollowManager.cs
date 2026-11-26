using System.Collections.Generic;
using System.Linq;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using UnityEngine;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer;
// kydl:read-only-observer - this file only READS players (name, position, health bar) to choose what to show; it never moves, commands or spawns a creature, so FlightRecorder.Track is not needed (PROJECT_RULES 28).

public static class FollowManager
{
    /// <summary>True if this character's health bar must be hidden.</summary>
    public static bool ShouldHide(Character c)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.ShouldHide", 2d)) ModLog.Every("FollowManager.ShouldHide", 2d, $"FollowManager.ShouldHide(c={c})");
        if (!ModSettings.Active) { if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.ShouldHide:17", 2d)) ModLog.Every("FollowManager.ShouldHide:17", 2d, $"FollowManager.ShouldHide: returns false (line 17) - inputs (c={c})"); return false; }                        // mod off (server switch or General > Enabled)
        if (ModSettings.ShowHealthOfAllPlayers.Value) { if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.ShouldHide:18", 2d)) ModLog.Every("FollowManager.ShouldHide:18", 2d, $"FollowManager.ShouldHide: returns false (line 18) - inputs (c={c})"); return false; }   // the player wants every health bar

        var followed = ModSettings.FollowedPlayer.Value;
        if (string.IsNullOrEmpty(followed)) { if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.ShouldHide:21", 2d)) ModLog.Every("FollowManager.ShouldHide:21", 2d, $"FollowManager.ShouldHide: returns false (line 21) - inputs (c={c})"); return false; }

        var p = c as Player;
        if (p == null) { if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.ShouldHide:24", 2d)) ModLog.Every("FollowManager.ShouldHide:24", 2d, $"FollowManager.ShouldHide: returns false (line 24) - inputs (c={c})"); return false; }                    // not a player
        if (p == Player.m_localPlayer) { if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.ShouldHide:25", 2d)) ModLog.Every("FollowManager.ShouldHide:25", 2d, $"FollowManager.ShouldHide: returns false (line 25) - inputs (c={c})"); return false; }    // never touch self

        // The followed name is saved in the config. While that player is offline there is nobody to
        // focus on, so every health bar stays visible instead of all of them being hidden.
        if (!IsFollowedOnline(followed)) { if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.ShouldHide:29", 2d)) ModLog.Every("FollowManager.ShouldHide:29", 2d, $"FollowManager.ShouldHide: returns false (line 29) - inputs (c={c})"); return false; }

        var name = p.GetPlayerName();
        bool hide = name != followed;
        if (!FFLog.IsVerbose) { var returnedAt33 = hide; if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.ShouldHide:33", 2d)) ModLog.Every("FollowManager.ShouldHide:33", 2d, $"FollowManager.ShouldHide: returns {returnedAt33} (line 33) - when !FFLog.IsVerbose: FFLog.IsVerbose={FFLog.IsVerbose}"); return returnedAt33; }   // avoid per-frame string building when not logging
        if (hide)
            FFLog.Every("hide:" + name, 10f, "ShouldHide: hiding health bar of '" + name + "' (following '" + followed + "')");
        else
            FFLog.Every("keep:" + name, 10f, "ShouldHide: keeping health bar of followed player '" + name + "'");
        { var returnedAt38 = hide; if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.ShouldHide:38", 2d)) ModLog.Every("FollowManager.ShouldHide:38", 2d, $"FollowManager.ShouldHide: returns {returnedAt38} (line 38)"); return returnedAt38; }
    }

    // ShouldHide runs for every character every frame: look the followed player up at most twice a second.
    private const float OnlineCheckInterval = 0.5f;
    private static string _onlineName;
    private static bool _online;
    private static float _nextOnlineCheck;

    private static bool IsFollowedOnline(string name)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.IsFollowedOnline", 2d)) ModLog.Every("FollowManager.IsFollowedOnline", 2d, $"FollowManager.IsFollowedOnline(name={name})");
        float now = Time.unscaledTime;
        if (name == _onlineName && now < _nextOnlineCheck) { var returnedAt51 = _online; if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.IsFollowedOnline:51", 2d)) ModLog.Every("FollowManager.IsFollowedOnline:51", 2d, $"FollowManager.IsFollowedOnline: returns {returnedAt51} (line 51) - when name == _onlineName && now < _nextOnlineCheck: name={name}, _onlineName={_onlineName}, now={now}, _nextOnlineCheck={_nextOnlineCheck}"); return returnedAt51; }

        _onlineName = name;
        _nextOnlineCheck = now + OnlineCheckInterval;
        bool online = GetStatus(name).Online;
        if (FFLog.IsVerbose)
            FFLog.Every("followed-online", 10f, "ShouldHide: followed player '" + name + "' online=" + online);
        _online = online;
        { var returnedAt59 = online; if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.IsFollowedOnline:59", 2d)) ModLog.Every("FollowManager.IsFollowedOnline:59", 2d, $"FollowManager.IsFollowedOnline: returns {returnedAt59} (line 59)"); return returnedAt59; }
    }

    /// <summary>All other players online (server list), else the ones loaded nearby.</summary>
    public static List<string> GetOtherPlayerNames()
    {
        var me = Player.m_localPlayer != null ? Player.m_localPlayer.GetPlayerName() : "";
        var names = new List<string>();

        var znet = ZNet.instance;
        if (znet != null)
            foreach (var info in znet.GetPlayerList())
                if (!string.IsNullOrEmpty(info.m_name) && info.m_name != me) names.Add(info.m_name);

        bool usedFallback = false;
        if (names.Count == 0)
        {
            usedFallback = true;
            foreach (var p in Player.GetAllPlayers())
                if (p != null && p != Player.m_localPlayer) names.Add(p.GetPlayerName());
        }

        var result = names.Distinct().OrderBy(n => n).ToList();
        if (FFLog.IsVerbose)   // do not build the string when it would be thrown away
            FFLog.Every("names", 5f, "GetOtherPlayerNames: me='" + me + "', znet=" + (znet != null) +
                ", fallbackToNearby=" + usedFallback + ", result=[" + string.Join(", ", result.ToArray()) + "]");
        { var returnedAt86 = result; if (RuleLog.IsOn()) ModLog.Verbose($"FollowManager.GetOtherPlayerNames: returns {returnedAt86} (line 86)"); return returnedAt86; }
    }

    // players who answered "I do not allow being followed" -> name -> Time.time of the answer
    private static readonly Dictionary<string, float> _denied = new();
    private const float DeniedShowSeconds = 60f;

    public static void MarkDenied(string name)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"FollowManager.MarkDenied(name={name})");
        if (string.IsNullOrEmpty(name)) { if (RuleLog.IsOn()) ModLog.Verbose($"FollowManager.MarkDenied: returns (line 96) - inputs (name={name})"); return; }
        _denied[name] = Time.time;
        if (ModSettings.FollowedPlayer.Value == name) SetFollowed("");
        ModSettings.SaveIfMenuClosed();
        Notify(name + " does not allow being followed");
        FFLog.Verbose("FollowManager: '" + name + "' denied being followed");
    }

    public static bool IsDenied(string name)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.IsDenied", 2d)) ModLog.Every("FollowManager.IsDenied", 2d, $"FollowManager.IsDenied(name={name})");
        float t;
        if (!_denied.TryGetValue(name, out t)) { if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.IsDenied:108", 2d)) ModLog.Every("FollowManager.IsDenied:108", 2d, $"FollowManager.IsDenied: returns false (line 108) - inputs (name={name})"); return false; }
        if (Time.time - t > DeniedShowSeconds) { _denied.Remove(name); { if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.IsDenied:109", 2d)) ModLog.Every("FollowManager.IsDenied:109", 2d, $"FollowManager.IsDenied: returns false (line 109) - inputs (name={name})"); return false; } }
        { if (RuleLog.IsOn() && ModLog.IsDue("FollowManager.IsDenied:110", 2d)) ModLog.Every("FollowManager.IsDenied:110", 2d, $"FollowManager.IsDenied: returns true (line 110) - inputs (name={name})"); return true; }
    }

    public enum PositionSource { None, Nearby, Map }

    public class PlayerStatus
    {
        public string Name;
        public bool Online;
        public PositionSource Source;
        public float Distance = -1f;   // metres, -1 = unknown
        public bool Denied;            // the player does not allow being followed

        /// <summary>Short text for the menu, e.g. "nearby - 42 m".</summary>
        public string Describe()
        {
            if (!Online) { if (RuleLog.IsOn()) ModLog.Verbose($"PlayerStatus.Describe: returns \"offline\" (line 127) - online={Online}"); return "offline"; }
            if (Denied) { if (RuleLog.IsOn()) ModLog.Verbose($"PlayerStatus.Describe: returns \"does not allow following\" (line 128) - denied={Denied}"); return "does not allow following"; }
            if (Distance < 0f && Source != PositionSource.None) { var returnedAt129 = Source == PositionSource.Nearby ? "nearby" : "map"; if (RuleLog.IsOn()) ModLog.Verbose($"PlayerStatus.Describe: returns {returnedAt129} (line 129) - when Distance < 0f && Source != PositionSource.None: PositionSource.None={PositionSource.None}"); return returnedAt129; }
            switch (Source)
            {
                case PositionSource.Nearby: { var returnedAt132 = "nearby - " + Distance.ToString("0") + " m"; if (RuleLog.IsOn()) ModLog.Verbose($"PlayerStatus.Describe: returns {returnedAt132} (line 132)"); return returnedAt132; }
                case PositionSource.Map:    { var returnedAt133 = "map - " + Distance.ToString("0") + " m"; if (RuleLog.IsOn()) ModLog.Verbose($"PlayerStatus.Describe: returns {returnedAt133} (line 133)"); return returnedAt133; }
                default:                    { if (RuleLog.IsOn()) ModLog.Verbose($"PlayerStatus.Describe: returns \"position hidden\" (line 134) - online={Online}, denied={Denied}"); return "position hidden"; }
            }
        }
    }

    /// <summary>Online state + best known position of a player (loaded object first, then server map position).</summary>
    public static PlayerStatus GetStatus(string name)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("PlayerStatus.GetStatus", 2d)) ModLog.Every("PlayerStatus.GetStatus", 2d, $"PlayerStatus.GetStatus(name={name})");
        var st = new PlayerStatus { Name = name, Denied = IsDenied(name) };
        var local = Player.m_localPlayer;

        foreach (var p in Player.GetAllPlayers())
        {
            if (p == null || p == local || p.GetPlayerName() != name) continue;
            st.Online = true;
            st.Source = PositionSource.Nearby;
            if (local != null) st.Distance = Vector3.Distance(local.transform.position, p.transform.position);
            { var returnedAt152 = st; if (RuleLog.IsOn() && ModLog.IsDue("PlayerStatus.GetStatus:152", 2d)) ModLog.Every("PlayerStatus.GetStatus:152", 2d, $"PlayerStatus.GetStatus: returns {returnedAt152} (line 152)"); return returnedAt152; }
        }

        var znet = ZNet.instance;
        if (znet != null)
        {
            foreach (var info in znet.GetPlayerList())
            {
                if (info.m_name != name) continue;
                st.Online = true;
                if (info.m_publicPosition)
                {
                    st.Source = PositionSource.Map;
                    if (local != null) st.Distance = Vector3.Distance(local.transform.position, info.m_position);
                }
                { var returnedAt167 = st; if (RuleLog.IsOn() && ModLog.IsDue("PlayerStatus.GetStatus:167", 2d)) ModLog.Every("PlayerStatus.GetStatus:167", 2d, $"PlayerStatus.GetStatus: returns {returnedAt167} (line 167)"); return returnedAt167; }
            }
        }
        { var returnedAt170 = st; if (RuleLog.IsOn() && ModLog.IsDue("PlayerStatus.GetStatus:170", 2d)) ModLog.Every("PlayerStatus.GetStatus:170", 2d, $"PlayerStatus.GetStatus: returns {returnedAt170} (line 170)"); return returnedAt170; }
    }

    public static void SetFollowed(string name)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"PlayerStatus.SetFollowed(name={name})");
        // Starting to follow is impossible while the mod is off for this player (stopping is always allowed).
        if (!string.IsNullOrEmpty(name) && !ModSettings.Active)
        {
            FFLog.Verbose("SetFollowed: refused, mod is switched off (server=" + ModSettings.ModActive + ", enabled=" + ModSettings.Enabled.Value + ")");
            Notify(ModSettings.ModActive
                ? "FocusFollowedPlayer is switched off (General > Enabled), cannot follow"
                : "The server admin has switched FocusFollowedPlayer off, cannot follow");
            { if (RuleLog.IsOn()) ModLog.Verbose($"PlayerStatus.SetFollowed: returns (line 183) - inputs (name={name})"); return; }
        }

        var old = ModSettings.FollowedPlayer.Value;
        ModSettings.FollowedPlayer.Value = name ?? "";
        FFLog.Verbose("SetFollowed: '" + old + "' -> '" + (name ?? "") + "'");
    }

    public static void Notify(string msg)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("PlayerStatus.Notify", 2d)) ModLog.Every("PlayerStatus.Notify", 2d, $"PlayerStatus.Notify(msg={msg})");
        var p = Player.m_localPlayer;
        bool alive = p != null;     // Unity null check (a destroyed player is not C# null, so "?." would not catch it)
        FFLog.Verbose("Notify: " + msg + (alive ? "" : " (no local player, not shown)"));
        if (alive) p.Message(MessageHud.MessageType.TopLeft, msg);
    }
}
