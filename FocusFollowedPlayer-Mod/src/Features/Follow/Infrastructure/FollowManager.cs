using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;

namespace FocusFollowedPlayer
{
    public static class FollowManager
    {
        /// <summary>True if this character's health bar must be hidden.</summary>
        public static bool ShouldHide(Character c)
        {
            if (!ModSettings.Active) return false;                        // mod off (server switch or General > Enabled)
            if (ModSettings.ShowHealthOfAllPlayers.Value) return false;   // the player wants every health bar

            var followed = ModSettings.FollowedPlayer.Value;
            if (string.IsNullOrEmpty(followed)) return false;

            var p = c as Player;
            if (p == null) return false;                    // not a player
            if (p == Player.m_localPlayer) return false;    // never touch self

            // The followed name is saved in the config. While that player is offline there is nobody to
            // focus on, so every health bar stays visible instead of all of them being hidden.
            if (!IsFollowedOnline(followed)) return false;

            var name = p.GetPlayerName();
            bool hide = name != followed;
            if (!FFLog.IsVerbose) return hide;   // avoid per-frame string building when not logging
            if (hide)
                FFLog.Every("hide:" + name, 10f, "ShouldHide: hiding health bar of '" + name + "' (following '" + followed + "')");
            else
                FFLog.Every("keep:" + name, 10f, "ShouldHide: keeping health bar of followed player '" + name + "'");
            return hide;
        }

        // ShouldHide runs for every character every frame: look the followed player up at most twice a second.
        private const float OnlineCheckInterval = 0.5f;
        private static string _onlineName;
        private static bool _online;
        private static float _nextOnlineCheck;

        private static bool IsFollowedOnline(string name)
        {
            float now = Time.unscaledTime;
            if (name == _onlineName && now < _nextOnlineCheck) return _online;

            _onlineName = name;
            _nextOnlineCheck = now + OnlineCheckInterval;
            bool online = GetStatus(name).Online;
            if (FFLog.IsVerbose)
                FFLog.Every("followed-online", 10f, "ShouldHide: followed player '" + name + "' online=" + online);
            _online = online;
            return online;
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
            return result;
        }

        // players who answered "I do not allow being followed" -> name -> Time.time of the answer
        private static readonly Dictionary<string, float> _denied = new();
        private const float DeniedShowSeconds = 60f;

        public static void MarkDenied(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            _denied[name] = Time.time;
            if (ModSettings.FollowedPlayer.Value == name) SetFollowed("");
            ModSettings.SaveIfMenuClosed();
            Notify(name + " does not allow being followed");
            FFLog.Verbose("FollowManager: '" + name + "' denied being followed");
        }

        public static bool IsDenied(string name)
        {
            float t;
            if (!_denied.TryGetValue(name, out t)) return false;
            if (Time.time - t > DeniedShowSeconds) { _denied.Remove(name); return false; }
            return true;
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
                if (!Online) return "offline";
                if (Denied) return "does not allow following";
                if (Distance < 0f && Source != PositionSource.None) return Source == PositionSource.Nearby ? "nearby" : "map";
                switch (Source)
                {
                    case PositionSource.Nearby: return "nearby - " + Distance.ToString("0") + " m";
                    case PositionSource.Map:    return "map - " + Distance.ToString("0") + " m";
                    default:                    return "position hidden";
                }
            }
        }

        /// <summary>Online state + best known position of a player (loaded object first, then server map position).</summary>
        public static PlayerStatus GetStatus(string name)
        {
            var st = new PlayerStatus { Name = name, Denied = IsDenied(name) };
            var local = Player.m_localPlayer;

            foreach (var p in Player.GetAllPlayers())
            {
                if (p == null || p == local || p.GetPlayerName() != name) continue;
                st.Online = true;
                st.Source = PositionSource.Nearby;
                if (local != null) st.Distance = Vector3.Distance(local.transform.position, p.transform.position);
                return st;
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
                    return st;
                }
            }
            return st;
        }

        public static void SetFollowed(string name)
        {
            // Starting to follow is impossible while the mod is off for this player (stopping is always allowed).
            if (!string.IsNullOrEmpty(name) && !ModSettings.Active)
            {
                FFLog.Verbose("SetFollowed: refused, mod is switched off (server=" + ModSettings.ModActive + ", enabled=" + ModSettings.Enabled.Value + ")");
                Notify(ModSettings.ModActive
                    ? "FocusFollowedPlayer is switched off (General > Enabled), cannot follow"
                    : "The server admin has switched FocusFollowedPlayer off, cannot follow");
                return;
            }

            var old = ModSettings.FollowedPlayer.Value;
            ModSettings.FollowedPlayer.Value = name ?? "";
            FFLog.Verbose("SetFollowed: '" + old + "' -> '" + (name ?? "") + "'");
        }

        public static void Notify(string msg)
        {
            var p = Player.m_localPlayer;
            bool alive = p != null;     // Unity null check (a destroyed player is not C# null, so "?." would not catch it)
            FFLog.Verbose("Notify: " + msg + (alive ? "" : " (no local player, not shown)"));
            if (alive) p.Message(MessageHud.MessageType.TopLeft, msg);
        }
    }
}
