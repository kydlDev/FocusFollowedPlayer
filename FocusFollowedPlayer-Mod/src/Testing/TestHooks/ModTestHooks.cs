// ModTestHooks.cs - DrakesTestLab hooks (spec 8.7) for the suite in ...

using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Presentation.Hub.Registration;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;

namespace FocusFollowedPlayer.Testing.TestHooks;

/// <summary>
///     DrakesTestLab hooks (spec 8.7) for the suite in tests/TestLab/suites/FocusFollowedPlayer. A hook is a static
///     method with [TestHook("name")]; DrakesTestLab finds it by the attribute's NAME (the mod has no reference to
///     DrakesTestLab; TestHookAttribute is compiled in from Claude\shared\KydlCore.Common\TestLabSupport.cs). Names
///     start with "FocusFollowedPlayer." so two mods never clash. Hooks call the REAL code paths (the feature registry,
///     the hub), never a copy of a rule. Reads return short values a suite compares with expect / contains / min / max.
/// </summary>
internal static class ModTestHooks
{
    /// Every test starts here (MIGRATION_PLAN C26, lessons TESTLAB_PLAYBOOK): the player on the open arena spot 70 m
    /// from the lab start, facing +z, god mode on.
    [TestHook("FocusFollowedPlayer.arena")]
    private static string Arena()
    {
        return TestArena.MovePlayer();
    }

    /// All Startup_* / World_* checks of InGameTests (the ones Kydl.GameProbe runs): "PASS: ..." or "FAIL: ...".
    [TestHook("FocusFollowedPlayer.selftest")]
    private static string SelfTest()
    {
        return TestLabSupport.RunInGameTests(typeof(InGameTests));
    }

    /// Is the feature running (FeatureRegistry state after its Enable switches)? ids: follow, glow, arrow,
    /// notifications.
    [TestHook("FocusFollowedPlayer.featureRunning")]
    private static bool FeatureRunning(string id)
    {
        return ModInstaller.Current != null && ModInstaller.Current.Features.IsRunning(id);
    }

    /// Is this tab (players, options, glow, arrow, alerts) registered in the KY hub right now (no stale tab after a
    /// feature stops)?
    [TestHook("FocusFollowedPlayer.tabRegistered")]
    private static bool TabRegistered(string id)
    {
        return KyHub.HasTab(Plugin.ModGuid, id);
    }

    /// The followed player's name ("" = nobody).
    [TestHook("FocusFollowedPlayer.followed")]
    private static string Followed()
    {
        return ModSettings.FollowedPlayer != null ? ModSettings.FollowedPlayer.Value : "";
    }

    /// Does the notification HUD draw its example right now (hub open on the Alerts tab)?
    [TestHook("FocusFollowedPlayer.alertsPreview")]
    private static bool AlertsPreview()
    {
        return HubTabs.AlertsPreview;
    }
}
