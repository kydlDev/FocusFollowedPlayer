using Kydl.Common;
using Kydl.Core.Features;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Features.Example.Application;
using FocusFollowedPlayer.Features.Example.Domain;
using FocusFollowedPlayer.Features.Example.Execution;
using FocusFollowedPlayer.Presentation.Hub.Registration;
using FocusFollowedPlayer.Presentation.Hub.ViewModels;

namespace FocusFollowedPlayer.Features.Example.Infrastructure
{
    /// <summary>
    /// EXAMPLE feature (template; replace / rename). The adapter: wires the handler + executor once, owns the game-side state, and on
    /// Start / Stop adds / removes everything it contributes (here: its KY hub tab). Gate: EnableAll only (a mod with several features gives
    /// each one its own [<Feature>] Enable and passes it to ModSettings.FeatureOn).
    /// </summary>
    internal sealed class ExampleFeature : IFeature
    {
        internal const string FeatureId = "example";
        readonly DependencyRegistry _deps;

        /// The current example value (state of this feature). Test hooks read it.
        internal float Value { get; private set; } = ExampleRules.Default;
        internal static ExampleFeature Instance { get; private set; }

        internal ExampleFeature(DependencyRegistry deps)
        {
            _deps = deps;
            var executor = new ExampleValueExecutor(new LocalOwnership(), SetValue);   // method group bound once
            deps.Commands.Register(new SetExampleValueHandler(executor, deps.Trace));
            Instance = this;
        }

        public string Id { get { return FeatureId; } }

        public bool IsEnabled() { return ModSettings.FeatureOn(null); }

        public bool Start()
        {
            bool tab = HubTabs.AddExampleTab(() => ExamplePageModel.Build(this, _deps.Commands));
            ModLog.Verbose("ExampleFeature: started (value " + Value + ", tab " + tab + ")");
            return tab;
        }

        public bool Stop()
        {
            bool gone = HubTabs.RemoveExampleTab();
            ModLog.Verbose("ExampleFeature: stopped (tab gone " + gone + ")");
            return gone;
        }

        void SetValue(float value)
        {
            ModLog.Verbose("ExampleFeature: value " + Value + " -> " + value);
            Value = value;
        }
    }
}
