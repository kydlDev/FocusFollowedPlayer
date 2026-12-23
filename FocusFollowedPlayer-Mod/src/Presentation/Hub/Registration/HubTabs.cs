// HubTabs.cs - What this mod puts into the KY hub of KydlCore (F6) - the mod DECLARES its tabs here, ...

using BepInEx.Configuration;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Core;
using FocusFollowedPlayer.Presentation.Hub.ViewModels;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;

namespace FocusFollowedPlayer.Presentation.Hub.Registration;

/// <summary>
///     What this mod puts into the KY hub of KydlCore (F6) - the mod DECLARES its tabs here, KydlCore draws them. There
///     is NO menu key, window or input lock in this mod: KydlCore owns them. Row 1 of the hub shows this mod
///     (SetModTitle), row 2 its tabs: Players (the Follow feature's own tab, added by its Start and removed by its
///     Stop), Options, Glow, Arrow and Alerts (the config sections, always there). Every config tab writes through to
///     the config at once, so what a player changes is live (the Alerts tab also shows an example notification on the
///     screen while it is open).
/// </summary>
internal static class HubTabs
{
    internal const string PlayersId = "players",
        OptionsId = "options",
        GlowId = "glow",
        ArrowId = "arrow",
        AlertsId = "alerts";

    private const int PlayersOrder = 0;
    private const int OptionsOrder = 10;
    private const int GlowOrder = 20;
    private const int ArrowOrder = 30;
    private const int AlertsOrder = 40;

    private static string _shownMod = "";
    private static string _shownTab = "";

    /// <summary>
    ///     True while the hub is open on this mod's Alerts tab: the notification HUD then draws an example so the
    ///     player sees what they set.
    /// </summary>
    internal static bool AlertsPreview => KyHub.IsOpen && _shownMod == Plugin.ModGuid && _shownTab == AlertsId;

    /// Once from ModInstaller.Install: the mod's title and its config tabs. Expected outcome: all four config tabs are
    /// registered.
    internal static bool RegisterModPage(ConfigFile config)
    {
        KyHub.SetModTitle(Plugin.ModGuid, Plugin.ModName);
        KyConfigText.RegisterTabs("Players", "Options", "Glow", "Arrow", "Alerts"); // translatable titles
        KyHub.TabShown -= OnTabShown;
        KyHub.TabShown += OnTabShown;
        KyTab options = KyHub.AddTab(Plugin.ModGuid, OptionsId, "Options", () => KyHub.ConfigEntries(config, "Genera" +
            "l", "Server", "DebugLog"), OptionsOrder);
        KyTab glow = KyHub.AddTab(Plugin.ModGuid, GlowId, "Glow", () => KyHub.ConfigEntries(config, "Glow"), GlowOrder);
        KyTab arrow = KyHub.AddTab(Plugin.ModGuid, ArrowId, "Arrow", () => KyHub.ConfigEntries(config, "Arro" +
            "w"), ArrowOrder);
        KyTab alerts = KyHub.AddTab(Plugin.ModGuid, AlertsId, "Alerts", () => KyHub.ConfigEntries(config,
            "Notifications"), AlertsOrder);
        bool ok = options != null && glow != null && arrow != null && alerts != null;
        ModLog.Verbose("HubTabs: title + config tabs " + (ok ? "registered" : "FAILED"));
        return ok;
    }

    private static void OnTabShown(object sender, KyTabShownEventArgs shown)
    {
        _shownMod = shown.ModGuid ?? "";
        _shownTab = shown.TabId ?? "";
        ModLog.Verbose($"HubTabs.OnTabShown: {_shownMod} / {_shownTab}");
    }

    /// The Follow feature's Players tab (its Start). The page is rebuilt by KydlCore every few seconds. Expected
    /// outcome: the tab is registered.
    internal static bool AddPlayersTab()
    {
        KyTab tab = KyHub.AddPage(Plugin.ModGuid, PlayersId, "Players", PlayersPage.Build, PlayersOrder, 2);
        ModLog.Verbose("HubTabs: players tab " + (tab != null ? "registered" : "FAILED"));
        return tab != null;
    }

    /// The Follow feature's Stop. Expected outcome: the tab is gone (true also when it was never there).
    internal static bool RemovePlayersTab()
    {
        bool gone = RemoveTab(PlayersId);
        ModLog.Verbose($"HubTabs.RemovePlayersTab: returns {gone}");
        return gone;
    }

    /// Mod unload: every tab of this mod is removed. Expected outcome: no tab of this mod is left.
    internal static bool UnregisterModPage()
    {
        KyHub.TabShown -= OnTabShown;
        bool gone = RemoveTab(OptionsId);
        gone &= RemoveTab(GlowId);
        gone &= RemoveTab(ArrowId);
        gone &= RemoveTab(AlertsId);
        bool unregisterModPage = gone;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"HubTabs.UnregisterModPage: returns {unregisterModPage}");
        }

        return unregisterModPage;
    }

    private static bool RemoveTab(string id)
    {
        bool removed = KyHub.RemoveTab(Plugin.ModGuid, id);
        bool gone = !KyHub.HasTab(Plugin.ModGuid, id);
        ModLog.Verbose("HubTabs: tab '" + id + "' " + (removed ? "removed" : "was not registered") + (gone
            ? ""
            : " - STILL THERE"));
        return gone;
    }
}
