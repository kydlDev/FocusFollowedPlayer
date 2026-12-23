// Plugin.cs - FocusFollowedPlayer: follow one player: hide other players' health bars, focus glow ...

using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using FocusFollowedPlayer.Arrow;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Core;
using FocusFollowedPlayer.Glow;
using FocusFollowedPlayer.Gui;
using FocusFollowedPlayer.Portals;
using FocusFollowedPlayer.Ui;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;
using KydlCore.Integrations.Harmony;

namespace FocusFollowedPlayer.Bootstrap;

/// <summary>
///     FocusFollowedPlayer: follow one player: hide other players' health bars, focus glow and arrow on the followed
///     player, portal notifications. Entry point. Order in Awake matters: log first, then the config (player settings),
///     then everything that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
// HARD dependency on KydlCore: BepInEx loads KydlCore first and refuses to load this mod without it (or with an older
// one). The version here = the KydlCore version in manifest.json (a test checks it).
[BepInDependency("com.kydldev.KydlCore", "1.3.0")]
// Following changes what other players see (health bars, map position, follow requests): everybody needs the same
// version - KyNetwork EveryoneMustHave in ModSettings.Bind (KydlCore 1.2.0, MIGRATION_PLAN part 0).
public sealed class Plugin : BaseUnityPlugin, IDisposable
{
    /// <summary>
    ///     Never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG heading
    ///     (tests check it).
    /// </summary>
    internal const string ModGuid = "com.kydldev.FocusFollowedPlayer";

    internal const string ModName = "FocusFollowedPlayer";
    internal const string ModVersion = "2.0.3";

    /// <summary>
    ///     Name prefix for every GameObject / Material / Mesh this mod creates (so we never touch our own clones).
    /// </summary>
    internal const string ObjPrefix = "FFP_";

    private ConfigReloader _cfgWatcher;
    private ModInstaller _installer;

    internal static Plugin Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll " +
                    "built " + File.GetLastWriteTime(typeof(Plugin).Assembly.Location).ToString("yyyy-MM-dd " +
                        "HH:mm:ss") + ")");

        // the UI kit, its log, the input lock and the F6 hub belong to KydlCore: this mod sets no log sink / owner /
        // lock and has no menu key
        Loc.Register(UiText.En); // every text a player sees is in translation/English.json (KydlCore 1.3.0)
        ModSettings.Bind(Config);
        KyConfigText.Register(Config); // after the last Bind: the settings page in the player's language
        RuleLog.Sink = ModLog.Verbose;
        // the pure code logs through ModLog (PROJECT_RULES 8, KydlCore D-103)
        RuleLog.DebugOn = () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value;
        _cfgWatcher = new ConfigReloader(Config);

        gameObject.AddComponent<GlowManager>();
        gameObject.AddComponent<ArrowManager>();
        gameObject.AddComponent<NotificationHud>();

        // Harmony patches live in src/Integrations/Harmony; each one asks the ModSettings whether its feature runs
        KyPatches.ApplyAll(new HarmonyLib.Harmony(ModGuid),
            "the health bar hiding, portal alerts and follow pings may not work");
        _installer = new ModInstaller(Config);
        bool installed = _installer.Install();
        // features + the mod's KY hub tabs (F6), started per their Enable switches
        Config.SettingChanged += OnSettingChanged; // a player's config change switches features at once
        ModLog.Verbose("Plugin: Awake finished (architecture " + Architecture.Tag + ", Harmony patches applied, " +
                       "installer " + (installed ? "ok" : "had failures") + ")");
    }

    private void Update()
    {
        if (_cfgWatcher != null)
        {
            _cfgWatcher.Tick();
        }

        try
        {
            PublicPositionSync.Tick();
            PublicPositionSync.TickFollowed();

            // m_localPlayer is also null between death and respawn: the remembered portals are only forgotten when the
            // world is left.
            if (ZNet.instance == null)
            {
                PortalTracker.Clear();
            }

            bool listening = Player.m_localPlayer != null && !KyHub.IsOpen && !PlayerTyping.Now();
            if (listening && (ModSettings.ToggleKey.Value.IsDown() || ModSettings.TogglePad.Down()))
            {
                Toggle();
            }

            if (RuleLog.IsOn())
            {
                ModLog.Every("Plugin.Update", RuleLog.StatusSeconds, $"Plugin.Update: keys read={listening}");
            }
        }
        catch (Exception ex)
        {
            if (RareErrors.IsDue("Plugin.Update"))
            {
                ModLog.Error($"Plugin.Update: caught {ex.GetType().FullName}: {ex.Message}, skipped this time " +
                             $"{ex.StackTrace}");
            }
        }
    }

    /// The player's own switch, by key.
    private static void Toggle()
    {
        bool on = !ModSettings.Enabled.Value;
        ModSettings.Enabled.Value = on;
        ModSettings.SaveAll();
        FollowManager.Notify(Loc.T(on ? "focusfollowedplayer_on" : "focusfollowedplayer_off"));
        ModLog.Verbose($"Plugin.Toggle: EnableMod={on}"); // not every frame
    }

    private void OnDestroy()
    {
        ModLog.Verbose($"Plugin.OnDestroy: features and patches are taken back, instance={Instance != null}");
        Dispose();
    }

    /// <summary>Takes everything back: features, patches, the bundle and the file watcher.</summary>
    public void Dispose()
    {
        Config.SettingChanged -= OnSettingChanged;
        try
        {
            KyPatches.Remove(new HarmonyLib.Harmony(ModGuid));
            ShaderProvider.Unload();
        }
        catch (InvalidOperationException ex)
        {
            ModLog.Error($"Plugin.Dispose: caught {ex.GetType().FullName}: {ex.Message}, the rest goes on");
        }

        _installer?.Uninstall();
        _installer = null;
        _cfgWatcher?.Dispose();
        _cfgWatcher = null;
        ModLog.Verbose($"Plugin.Dispose: watcher gone={_cfgWatcher == null}");
    }

    private void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        ModLog.Verbose($"Plugin.OnSettingChanged: {e.ChangedSetting.Definition} = {e.ChangedSetting.BoxedValue}");
        if (_installer != null)
        {
            _installer.Refresh();
        }
    }
}
