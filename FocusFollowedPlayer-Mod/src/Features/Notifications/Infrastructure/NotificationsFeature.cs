using Kydl.Common;
using Kydl.Core.Features;
using FocusFollowedPlayer.Configuration;

namespace FocusFollowedPlayer.Features.Notifications.Infrastructure
{
    /// <summary>Portal notifications of the followed player. Gate: ModSettings.FeatureOn(ModSettings.NotifyPortals)</summary>
    internal sealed class NotificationsFeature : IFeature
    {
        internal const string FeatureId = "notifications";
        internal static bool Running { get; private set; }
        public string Id { get { return FeatureId; } }
        public bool IsEnabled() { return ModSettings.FeatureOn(ModSettings.NotifyPortals); }
        public bool Start() { Running = true;  ModLog.Verbose("NotificationsFeature: started"); return Running; }
        public bool Stop() {  Running = false; ModLog.Verbose("NotificationsFeature: stopped"); return !Running; }
    }
}