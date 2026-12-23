// FollowFeature.cs - Following a player: health bar hiding, follow requests, map position sharing, the hub ...

using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Presentation.Hub.Registration;
using KydlCore.Common;
using KydlCore.Core;

namespace FocusFollowedPlayer.Features.Follow.Infrastructure;

/// <summary>
///     Following a player: health bar hiding, follow requests, map position sharing, the hub Players tab. Gate:
///     ModSettings.On
/// </summary>
internal sealed class FollowFeature : IFeature
{
    internal const string FeatureId = "follow";
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.On;
        ModLog.Verbose($"FollowFeature.IsEnabled: returns {enabled}");
        return enabled;
    }

    public bool Start()
    {
        Running = true;
        HubTabs.AddPlayersTab();
        ModLog.Verbose($"FollowFeature: started - running={Running}, Players tab added");
        return Running;
    }

    public bool Stop()
    {
        HubTabs.RemovePlayersTab();
        Running = false;
        ModLog.Verbose($"FollowFeature: stopped - running={Running}, Players tab removed");
        return !Running;
    }
}
