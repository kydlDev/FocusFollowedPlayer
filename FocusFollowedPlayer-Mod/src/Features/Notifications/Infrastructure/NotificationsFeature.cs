using FocusFollowedPlayer.Configuration;
using KydlCore.Common;
using KydlCore.Core;

namespace FocusFollowedPlayer.Features.Notifications.Infrastructure;

/// <summary>Portal notifications of the followed player. Gate:
/// ModSettings.FeatureOn(ModSettings.NotifyPortals)</summary>
internal sealed class NotificationsFeature : IFeature
{
    internal const string FeatureId = "notifications";
    internal static bool Running { get; private set; }
    public string Id { get { return FeatureId; } }
    public bool IsEnabled() { return ModSettings.FeatureOn(ModSettings.NotifyPortals); }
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
