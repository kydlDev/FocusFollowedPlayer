// InGameTests.cs - In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds ...

using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using KydlCore.Common;

namespace FocusFollowedPlayer.Testing;

/// <summary>
///     In-game tests run by the user's Kydl.GameProbe (dev tool, never a dependency: it finds this class by its NAME
///     `InGameTests`). Startup_* run when the main menu is reached, World_* run 5 s after a world is loaded, both again
///     on GameProbe's RetestKey (PageDown). Each method: static, no parameters, returns a text starting with PASS /
///     FAIL / SKIP and the detail with numbers and units. null or an exception counts as FAIL. Keep them cheap and
///     read-only.
/// </summary>
internal static class InGameTests
{
    /// The player config is bound and the mod is switched on.
    internal static string Startup_ConfigBound()
    {
        return TestLabSupport.ConfigBound(ModSettings.Enabled,
            ModSettings.DebugLog);
    }

    /// The installer ran and the feature registry holds the mod's features (each started per its Enable switch).
    internal static string Startup_FeaturesInstalled()
    {
        return TestLabSupport.FeaturesInstalled(ModInstaller.Current);
    }

    /// KydlCore (hard dependency, T-070) is loaded: it owns the KY hub (F6) with this mod's tabs.
    internal static string Startup_CoreLoaded()
    {
        return TestLabSupport.PluginLoaded("com.kydldev.KydlCore");
    }

    /// The local player exists once a world is loaded (example of a World_ test; replace with the mod's own checks).
    internal static string World_PlayerPresent()
    {
        return TestLabSupport.PlayerPresent();
    }
}
