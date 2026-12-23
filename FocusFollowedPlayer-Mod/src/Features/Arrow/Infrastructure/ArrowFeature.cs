using FocusFollowedPlayer.Configuration;
using KydlCore.Common;
using KydlCore.Core;

namespace FocusFollowedPlayer.Features.Arrow.Infrastructure;

/// <summary>Arrow pointing to the followed player when far away. Gate:
/// ModSettings.FeatureOn(ModSettings.ArrowEnabled)</summary>
internal sealed class ArrowFeature : IFeature
{
    internal const string FeatureId = "arrow";
    internal static bool Running { get; private set; }
    public string Id { get { return FeatureId; } }
    public bool IsEnabled() { return ModSettings.FeatureOn(ModSettings.ArrowEnabled); }
    public bool Start()
    {
        Running = true;
        ModLog.Verbose($"ArrowFeature: started - running={Running}");
        return Running;
    }
    public bool Stop()
    {
        Running = false;
        ModLog.Verbose($"ArrowFeature: stopped - running={Running}");
        return !Running;
    }
}
