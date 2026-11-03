using BepInEx.Configuration;
using KydlCore.Common;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Presentation.Hub.ViewModels;

namespace FocusFollowedPlayer.Presentation.Hub.Registration
{
    /// <summary>
    /// What this mod puts into the KY hub of KydlCore (F6) - the mod DECLARES its tabs here, KydlCore draws them. There is NO menu key, window or input
    /// lock in this mod: KydlCore owns them. Row 1 of the hub shows this mod (SetModTitle), row 2 its tabs: Players (the Follow feature's own tab, added by
    /// its Start and removed by its Stop), Options, Glow, Arrow and Alerts (the config sections, always there). Every config tab writes through to the
    /// config at once, so what a player changes is live (the Alerts tab also shows an example notification on the screen while it is open).
    /// </summary>
    internal static class HubTabs
    {
        internal const string PlayersId = "players", OptionsId = "options", GlowId = "glow", ArrowId = "arrow", AlertsId = "alerts";
        const int PlayersOrder = 0, OptionsOrder = 10, GlowOrder = 20, ArrowOrder = 30, AlertsOrder = 40;

        static string _shownMod = "", _shownTab = "";

        /// <summary>True while the hub is open on this mod's Alerts tab: the notification HUD then draws an example so the player sees what they set.</summary>
        internal static bool AlertsPreview
        {
            get { return global::KydlCore.Features.Hub.Contracts.KyHub.IsOpen && _shownMod == Plugin.ModGuid && _shownTab == AlertsId; }
        }

        /// Once from ModInstaller.Install: the mod's title and its config tabs. Expected outcome: all four config tabs are registered.
        internal static bool RegisterModPage(ConfigFile config)
        {
            global::KydlCore.Features.Hub.Contracts.KyHub.SetModTitle(Plugin.ModGuid, Plugin.ModName);
            global::KydlCore.Features.Hub.Contracts.KyHub.TabShown -= OnTabShown;
            global::KydlCore.Features.Hub.Contracts.KyHub.TabShown += OnTabShown;
            var options = global::KydlCore.Features.Hub.Contracts.KyHub.AddTab(Plugin.ModGuid, OptionsId, "Options", () => global::KydlCore.Features.Hub.Contracts.KyHub.ConfigEntries(config, "General", "Server", "DebugLog"), OptionsOrder);
            var glow = global::KydlCore.Features.Hub.Contracts.KyHub.AddTab(Plugin.ModGuid, GlowId, "Glow", () => global::KydlCore.Features.Hub.Contracts.KyHub.ConfigEntries(config, "Glow"), GlowOrder);
            var arrow = global::KydlCore.Features.Hub.Contracts.KyHub.AddTab(Plugin.ModGuid, ArrowId, "Arrow", () => global::KydlCore.Features.Hub.Contracts.KyHub.ConfigEntries(config, "Arrow"), ArrowOrder);
            var alerts = global::KydlCore.Features.Hub.Contracts.KyHub.AddTab(Plugin.ModGuid, AlertsId, "Alerts", () => global::KydlCore.Features.Hub.Contracts.KyHub.ConfigEntries(config, "Notifications"), AlertsOrder);
            bool ok = options != null && glow != null && arrow != null && alerts != null;
            ModLog.Verbose("HubTabs: title + config tabs " + (ok ? "registered" : "FAILED"));
            return ok;
        }

        static void OnTabShown(string modGuid, string tabId) { _shownMod = modGuid ?? ""; _shownTab = tabId ?? ""; }

        /// The Follow feature's Players tab (its Start). The page is rebuilt by KydlCore every few seconds. Expected outcome: the tab is registered.
        internal static bool AddPlayersTab()
        {
            var tab = global::KydlCore.Features.Hub.Contracts.KyHub.AddPage(Plugin.ModGuid, PlayersId, "Players", PlayersPage.Build, PlayersOrder, 2);
            ModLog.Verbose("HubTabs: players tab " + (tab != null ? "registered" : "FAILED"));
            return tab != null;
        }

        /// The Follow feature's Stop. Expected outcome: the tab is gone (true also when it was never there).
        internal static bool RemovePlayersTab() { return RemoveTab(PlayersId); }

        /// Mod unload: every tab of this mod is removed. Expected outcome: no tab of this mod is left.
        internal static bool UnregisterModPage()
        {
            global::KydlCore.Features.Hub.Contracts.KyHub.TabShown -= OnTabShown;
            bool gone = RemoveTab(OptionsId);
            gone &= RemoveTab(GlowId);
            gone &= RemoveTab(ArrowId);
            gone &= RemoveTab(AlertsId);
            return gone;
        }

        static bool RemoveTab(string id)
        {
            bool removed = global::KydlCore.Features.Hub.Contracts.KyHub.RemoveTab(Plugin.ModGuid, id);
            bool gone = !global::KydlCore.Features.Hub.Contracts.KyHub.HasTab(Plugin.ModGuid, id);
            ModLog.Verbose("HubTabs: tab '" + id + "' " + (removed ? "removed" : "was not registered") + (gone ? "" : " - STILL THERE"));
            return gone;
        }
    }
}
