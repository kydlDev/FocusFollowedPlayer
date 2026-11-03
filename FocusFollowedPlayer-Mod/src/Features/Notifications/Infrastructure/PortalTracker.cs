using System;
using System.Collections.Generic;
using FocusFollowedPlayer.Gui;
using UnityEngine;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;

namespace FocusFollowedPlayer.Portals
{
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
            ZRoutedRpc.instance.Register(RpcName, new Action<long, string>(RPC_PortalUsed));
            FFLog.Verbose("PortalTracker: RPC '" + RpcName + "' registered");
        }

        public static string Display(string portal)
        {
            return string.IsNullOrEmpty(portal) ? " (unnamed portal) " : " " + portal;
        }

        /// <summary>Notification: "Followed player {player_name} used portal " + bold "{portal_name}".</summary>
        public static string LinePrefix(string playerName)
        {
            return "Followed player " + playerName + " used portal ";
        }

        private static void ShowLine(string playerName, string portal)
        {
            NotificationHud.Show(LinePrefix(playerName), Display(portal));
        }

        public static bool TryGetPending(string playerName, out string portal)
        {
            portal = null;
            if (string.IsNullOrEmpty(playerName)) return false;
            return _pending.TryGetValue(playerName, out portal);
        }

        public static void Clear()
        {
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
            if (string.IsNullOrEmpty(s)) return "";

            if (s.Length > MaxRawLength) s = s.Substring(0, MaxRawLength);
            s = RichTextTag.Replace(s, "");
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (var ch in s)
                if (!char.IsControl(ch)) sb.Append(ch);

            s = sb.ToString().Trim();
            if (s.Length > MaxPortalNameLength) s = s.Substring(0, MaxPortalNameLength).TrimEnd();
            return s;
        }

        private static bool SameName(string a, string b)
        {
            return string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
        }

        // ---- the LOCAL player took a portal (called from the Harmony patch) ----
        public static void OnLocalPortalUsed(string portal)
        {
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
            if (!ModSettings.Active || !ModSettings.AllowFollowAndShare.Value) return;
            var rpc = ZRoutedRpc.instance;
            if (rpc == null) return;
            rpc.InvokeRoutedRPC(ZRoutedRpc.Everybody, RpcName, new object[] { portal });
        }

        // ---- another player took a portal (runs on every client) ----
        private static void RPC_PortalUsed(long sender, string portal)
        {
            try
            {
                if (!ModSettings.Active) return;

                var znet = ZNet.instance;
                if (znet == null || sender == 0L) return;   // sender 0 would match any player without a character ID

                string name = null;
                foreach (var info in znet.GetPlayerList())
                {
                    if (info.m_characterID.UserID != sender) continue;
                    name = info.m_name;
                    break;
                }
                if (string.IsNullOrEmpty(name)) return;

                var me = Player.m_localPlayer;
                if (me == null || name == me.GetPlayerName()) return;   // my own broadcast coming back

                portal = Sanitize(portal);   // text from another client: never shown as received
                _pending[name] = portal;
                FFLog.Verbose("PortalTracker: '" + name + "' took portal '" + portal + "'");

                if (ModSettings.NotifyPortals.Value && name == (ModSettings.FollowedPlayer.Value ?? ""))
                    ShowLine(name, portal);
            }
            catch (Exception ex)
            {
                FFLog.Error("PortalTracker.RPC_PortalUsed failed", ex);
            }
        }
    }
}
