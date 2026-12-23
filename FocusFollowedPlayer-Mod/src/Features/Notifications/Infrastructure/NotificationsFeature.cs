// NotificationsFeature.cs - Portal notifications of the followed player. Gate: ...

using FocusFollowedPlayer.Configuration;
using KydlCore.Common;
using KydlCore.Core;

namespace FocusFollowedPlayer.Features.Notifications.Infrastructure;

/// <summary>
///     Portal notifications of the followed player. Gate: ModSettings.FeatureOn(ModSettings.NotifyPortals)
/// </summary>
internal sealed class NotificationsFeature : IFeature
{
    internal const string FeatureId = "notifications";
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(ModSettings.NotifyPortals);
        ModLog.Verbose($"NotificationsFeature.IsEnabled: returns {enabled}");
        return enabled;
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose($"NotificationsFeature: started - running={Running}");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        ModLog.Verbose($"NotificationsFeature: stopped - running={Running}");
        return !Running;
    }
}
