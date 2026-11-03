using Kydl.Common;
using Kydl.Core.Features;
using FocusFollowedPlayer.Configuration;

namespace FocusFollowedPlayer.Features.Glow.Infrastructure
{
    /// <summary>Glowing outline around the followed player. Gate: ModSettings.FeatureOn(ModSettings.GlowEnabled)</summary>
    internal sealed class GlowFeature : IFeature
    {
        internal const string FeatureId = "glow";
        internal static bool Running { get; private set; }
        public string Id { get { return FeatureId; } }
        public bool IsEnabled() { return ModSettings.FeatureOn(ModSettings.GlowEnabled); }
        public bool Start() { Running = true;  ModLog.Verbose("GlowFeature: started"); return Running; }
        public bool Stop() {  Running = false; ModLog.Verbose("GlowFeature: stopped"); return !Running; }
    }
}