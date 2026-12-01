using System.Collections.Generic;

namespace FocusFollowedPlayer.Ui
{
    /// <summary>
    /// Player-facing text of the mod, English only (user rule: no other languages). Shared by the game (registered in Plugin.Awake through KydlCore.Common.Loc)
    /// and the Unity preview (English). Every key starts with "focusfollowedplayer_" so it never clashes with another mod.
    /// </summary>
    internal static class UiText
    {
        internal static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            { "focusfollowedplayer_menu_title", "FocusFollowedPlayer" },
            { "focusfollowedplayer_menu_footer", "Esc to close" },
            { "focusfollowedplayer_tab_example", "Example" },
            { "focusfollowedplayer_tab_settings", "Settings" },
            { "focusfollowedplayer_tab_example_section", "Example" },
            { "focusfollowedplayer_tab_example_note", "This is the starting tab of the mod in the KY hub (F6). Replace its content in ExampleTabView." },
            { "focusfollowedplayer_tab_example_slider", "Example value" },
        };


        /// English text (the Unity preview; the game reads the same table through KydlCore.Common.Loc).
        internal static string English(string key)
        {
            string s;
            return En.TryGetValue(key, out s) ? s : key;
        }
    }
}
