using Kydl.Common;
using Kydl.Core.Features;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Presentation.Hub.Registration;

namespace FocusFollowedPlayer.Features.Follow.Infrastructure
{
    /// <summary>Following a player: health bar hiding, follow requests, map position sharing, the hub Players tab. Gate: ModSettings.On</summary>
    internal sealed class FollowFeature : IFeature
    {
        internal const string FeatureId = "follow";
        internal static bool Running { get; private set; }
        public string Id { get { return FeatureId; } }
        public bool IsEnabled() { return ModSettings.On; }
        public bool Start() { Running = true; HubTabs.AddPlayersTab(); ModLog.Verbose("FollowFeature: started"); return Running; }
        public bool Stop() { HubTabs.RemovePlayersTab(); Running = false; ModLog.Verbose("FollowFeature: stopped"); return !Running; }
    }
}