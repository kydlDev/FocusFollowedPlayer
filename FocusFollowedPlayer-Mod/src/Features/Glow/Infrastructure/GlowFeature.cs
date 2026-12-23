// GlowFeature.cs - Glowing outline around the followed player. Gate: ...

using FocusFollowedPlayer.Configuration;
using KydlCore.Common;
using KydlCore.Core;

namespace FocusFollowedPlayer.Features.Glow.Infrastructure;

/// <summary>Glowing outline around the followed player. Gate: ModSettings.FeatureOn(ModSettings.GlowEnabled)</summary>
internal sealed class GlowFeature : IFeature
{
    internal const string FeatureId = "glow";
    internal static bool Running { get; private set; }
    public string Id => FeatureId;

    public bool IsEnabled()
    {
        bool enabled = ModSettings.FeatureOn(ModSettings.GlowEnabled);
        ModLog.Verbose($"GlowFeature.IsEnabled: returns {enabled}");
        return enabled;
    }

    public bool Start()
    {
        Running = true;
        ModLog.Verbose($"GlowFeature: started - running={Running}");
        return Running;
    }

    public bool Stop()
    {
        Running = false;
        ModLog.Verbose($"GlowFeature: stopped - running={Running}");
        return !Running;
    }
}
