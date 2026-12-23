using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using FocusFollowedPlayer.Arrow;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Glow;
using FocusFollowedPlayer.Gui;
using FocusFollowedPlayer.Patches;
using FocusFollowedPlayer.Portals;
using KydlCore.Common;
using FocusFollowedPlayer.Core;

namespace FocusFollowedPlayer.Bootstrap;

/// <summary>
/// FocusFollowedPlayer: follow one player: hide other players' health bars, focus glow and arrow on the followed
/// player, portal notifications. Entry point. Order in Awake matters: log first, then the config (player settings),
/// then everything that uses them.
/// </summary>
[BepInPlugin(ModGuid, ModName, ModVersion)]
// HARD dependency on KydlCore: BepInEx loads KydlCore first and refuses to load this mod without it (or with an older
// one). The version here = the KydlCore version in manifest.json (a test checks it).
[BepInDependency("com.kydldev.KydlCore", "1.3.0")]
// Following changes what other players see (health bars, map position, follow requests): everybody needs the same
// version - KyNetwork EveryoneMustHave in ModSettings.Bind (KydlCore 1.2.0, MIGRATION_PLAN part 0).
public class Plugin : BaseUnityPlugin
{
    /// <summary>Never changes after the first release. ModVersion = manifest.json version_number = newest CHANGELOG
    /// heading (tests check it).</summary>
    public const string ModGuid = "com.kydldev.FocusFollowedPlayer";
    public const string ModName = "FocusFollowedPlayer";
    public const string ModVersion = "2.0.3";

    /// <summary>Name prefix for every GameObject / Material / Mesh this mod creates (so we never touch our own
    /// clones).</summary>
    public const string ObjPrefix = "FFP_";

    internal static Plugin Instance { get; private set; }
    ConfigReloader _cfgWatcher;
    ModInstaller _installer;

    void Awake()
    {
        Instance = this;
        ModLog.Init(Logger, ModName, () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value);
        ModLog.Info(ModName + " " + ModVersion + " loaded (dll " +
            "built " + File.GetLastWriteTime(Assembly.GetExecutingAssembly().Location).ToString("yyyy-MM-dd " +
                "HH:mm:ss") + ")");

        // the UI kit, its log, the input lock and the F6 hub belong to KydlCore: this mod sets no log sink / owner /
        // lock and has no menu key
        Loc.Register(Ui.UiText.En); // every text a player sees is in translation/English.json (KydlCore 1.3.0)
        ModSettings.Bind(Config);
        KyConfigText.Register(Config); // after the last Bind: the settings page in the player's language
        FocusFollowedPlayer.Core.RuleLog.Sink = ModLog.Verbose;
        // the pure code logs through ModLog (PROJECT_RULES 8, KydlCore D-103)
        FocusFollowedPlayer.Core.RuleLog.DebugOn = () => ModSettings.DebugLog != null && ModSettings.DebugLog.Value;
        _cfgWatcher = new ConfigReloader(Config);

        gameObject.AddComponent<GlowManager>();
        gameObject.AddComponent<ArrowManager>();
        gameObject.AddComponent<NotificationHud>();

        // Harmony patches live in src/Integrations/Harmony; each one asks the ModSettings whether its feature runs
        PatchInstaller.Apply(ModGuid, Assembly.GetExecutingAssembly());
        _installer = new ModInstaller(Config);
        bool installed = _installer.Install();
        // features + the mod's KY hub tabs (F6), started per their Enable switches
        Config.SettingChanged += OnSettingChanged;      // a player's config change switches features at once
        ModLog.Verbose("Plugin: Awake finished (architecture " + Core.Architecture.Tag + ", Harmony patches applied, " +
            "installer " + (installed ? "ok" : "had failures") + ")");
    }

    void OnSettingChanged(object sender, SettingChangedEventArgs e)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"Plugin.OnSettingChanged(sender={sender}, e={e})");
        var s = e.ChangedSetting;
        FFLog.Debounced("cfg:" + s.Definition.Section + "/" + s.Definition.Key, "Setting changed: " +
            "[" + s.Definition.Section + "] " + s.Definition.Key + " = " + s.BoxedValue);
        if (_installer != null) _installer.Refresh();
    }

    void Update()
    {
        if (_cfgWatcher != null) _cfgWatcher.Tick();
        try
        {
            FFLog.Flush();
            PublicPositionSync.Tick();
            PublicPositionSync.TickFollowed();

            // m_localPlayer is also null between death and respawn. The remembered portals are only forgotten when the
            // world is left.
            if (ZNet.instance == null) PortalTracker.Clear();
            if (Player.m_localPlayer == null)
            {
                if (RuleLog.IsOn()) ModLog.Every("Plugin.Update:86", RuleLog.StatusSeconds, $"Plugin.Update: returns " +
                    $"- when Player.m_localPlayer == null: Player.m_localPlayer={(Player.m_localPlayer)}");
                return;
            }
            if (global::KydlCore.Features.Hub.Contracts.KyHub.IsOpen || IsTyping())
            {
                if (RuleLog.IsOn()) ModLog.Every("Plugin.Update:87", RuleLog.StatusSeconds, $"Plugin.Update: returns " +
                    $"- when global::KydlCore.Features.Hub.Contracts.KyHub.IsOpen || IsTyping(): " +
                    $"KydlCore.Features.Hub.Contracts.KyHub.IsOpen=" +
                    $"{(global::KydlCore.Features.Hub.Contracts.KyHub.IsOpen)}");
                return;
            }

            if (ModSettings.ToggleKey.Value.IsDown() || ModSettings.TogglePad.Down())
            {
                ModSettings.Enabled.Value = !ModSettings.Enabled.Value;
                ModLog.Verbose("Plugin: toggle key pressed -> EnableMod=" + ModSettings.Enabled.Value);
                ModSettings.SaveAll();
                FollowManager.Notify(Loc.T(ModSettings.Enabled.Value ? "focusfollowedplayer_on" : "focusfollowedplaye" +
                    "r_off"));
            }
        }
        catch (InvalidOperationException ex)
        {
            FFLog.ErrorThrottled("Plugin.Update", "Update failed", ex);
            if (RuleLog.IsOn()) ModLog.Every("Plugin.Update:ioe", RuleLog.StatusSeconds, $"Plugin.Update: caught " +
                $"{ex.GetType().FullName}: {ex.Message} - this frame's key check is skipped");
        }
        catch (NullReferenceException ex)
        {
            FFLog.ErrorThrottled("Plugin.Update", "Update failed", ex);
            if (RuleLog.IsOn()) ModLog.Every("Plugin.Update:nre", RuleLog.StatusSeconds, $"Plugin.Update: caught " +
                $"{ex.GetType().FullName}: {ex.Message} - this frame's key check is skipped");
        }
    }

    static bool IsTyping()
    {
        if (RuleLog.IsOn()) ModLog.Every("Plugin.IsTyping", RuleLog.StatusSeconds, $"Plugin.IsTyping() - " +
            $"chat={(Chat.instance != null && Chat.instance.HasFocus())}, console={Console.IsVisible()}, " +
            $"text={TextInput.IsVisible()}, menu={Menu.IsVisible()}");
        return (Chat.instance != null && Chat.instance.HasFocus())
            || Console.IsVisible()
            || TextInput.IsVisible()
            || Menu.IsVisible();
    }

    void OnDestroy()
    {
        Config.SettingChanged -= OnSettingChanged;
        ModLog.Verbose($"Plugin: unpatching ({ModGuid}) and unloading the bundle - instance={(Instance != null)}");
        try
        {
            PatchInstaller.Remove(ModGuid);
            ShaderProvider.Unload();
        }
        catch (InvalidOperationException ex)
        {
            FFLog.Error("Plugin: OnDestroy failed", ex);
            ModLog.Verbose($"Plugin.OnDestroy: caught {ex.GetType().FullName}: {ex.Message} - the rest of the " +
                $"clean-up is skipped (the game is closing)");
        }
        if (_installer != null) { _installer.Uninstall(); _installer = null; }
        if (_cfgWatcher != null) { _cfgWatcher.Dispose(); _cfgWatcher = null; }
    }
}
