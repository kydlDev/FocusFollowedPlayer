using System.Collections.Generic;

namespace FocusFollowedPlayer.Ui
{
    /// <summary>
    /// Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in
    /// Plugin.Awake through KydlCore.Common.Loc) and the Unity preview (English). Every key starts with
    /// "focusfollowedplayer_" so it never clashes with another mod.
    /// </summary>
    internal static class UiText
    {
        internal static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "focusfollowedplayer_on", "FocusFollowedPlayer: ON" },
            { "focusfollowedplayer_off", "FocusFollowedPlayer: OFF" },
            { "focusfollowedplayer_denied", "{0} does not allow being followed" },
            { "focusfollowedplayer_off_self", "FocusFollowedPlayer is switched off (General > Enable Mod), cannot " +
                "follow" },
            { "focusfollowedplayer_off_admin", "The server admin has switched FocusFollowedPlayer off, cannot follow" },
            { "focusfollowedplayer_share_on", "FocusFollowedPlayer: map position sharing turned ON (requested)" },
            { "focusfollowedplayer_share_off", "FocusFollowedPlayer: map position sharing turned OFF again (nobody " +
                "follows you)" },
            { "focusfollowedplayer_status_offline", "offline" },
            { "focusfollowedplayer_status_denied", "does not allow following" },
            { "focusfollowedplayer_status_nearby", "nearby" },
            { "focusfollowedplayer_status_map", "map" },
            { "focusfollowedplayer_status_nearby_m", "nearby - {0} m" },
            { "focusfollowedplayer_status_map_m", "map - {0} m" },
            { "focusfollowedplayer_status_hidden", "position hidden" },
            { "focusfollowedplayer_portal_line", "Followed player {0} used portal " },
            { "focusfollowedplayer_portal_unnamed", "(unnamed portal)" },
            { "focusfollowedplayer_example_player", "Example" },
            { "focusfollowedplayer_example_portal", "Example Portal" },
            { "focusfollowedplayer_following", "Following" },
            { "focusfollowedplayer_followed", "Followed player" },
            { "focusfollowedplayer_nobody", "Nobody" },
            { "focusfollowedplayer_followed_value", "{0}  ({1})" },
            { "focusfollowedplayer_followed_portal", "{0}  |  Portal: {1}" },
            { "focusfollowedplayer_stop", "Stop following" },
            { "focusfollowedplayer_online", "Players online" },
            { "focusfollowedplayer_online_none", "No other players online." },
            { "focusfollowedplayer_portal", "Portal: {0}" },
            { "focusfollowedplayer_unfollow", "Unfollow" },
            { "focusfollowedplayer_follow", "Follow" },
            { "focusfollowedplayer_col_player", "Player" },
            { "focusfollowedplayer_col_status", "Status" },
            { "focusfollowedplayer_col_portal", "Portal" },
            { "focusfollowedplayer_online_note", "Follow a player to hide the other health bars and get the glow and " +
                "arrow on them. Follow again to stop." },
        };


        /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
        internal static string English(string key)
        {
            string s;
            return En.TryGetValue(key, out s) ? s : key;
        }
    }
}
