// ModSettings.cs - All settings in one place (user rule, every mod). PLAYER CONFIG = the BepInEx entries ...

using System.Collections;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Core;
using KydlCore.Common;
using UnityEngine;

namespace FocusFollowedPlayer.Configuration;

/// <summary>
///     All settings in one place (user rule, every mod). PLAYER CONFIG = the BepInEx entries below, bound once from
///     Plugin.Awake; every functionality has its own [Section] Enable, [General] EnableMod switches the whole mod,
///     [DebugLog] Enable the detail log. There is no menu key: the menu is a set of tabs in the KY hub (F6, KydlCore).
///     Descriptions never mention older versions.
/// </summary>
internal static class ModSettings
{
    /// <summary>Glow intensity (HDR multiplier) hard limits. Default is 0.5.</summary>
    internal const float GlowIntensityMin = 0.1f;

    internal const float GlowIntensityMax = 1f;
    internal const float GlowIntensityDefault = 0.5f;

    /// <summary>Glow / arrow activation distance limits (m), default 100.</summary>
    internal const float RangeMin = 25f;

    internal const float RangeMax = 200f;
    internal const float RangeDefault = 100f;

    private const float SmallestGlowWidth = 0.5f;
    private const float DefaultGlowWidth = 2f;
    private const float LargestGlowWidth = 12f;
    private const float SmallestArrow = 0.5f;
    private const float DefaultArrowHeight = 3f;
    private const float LargestArrowHeight = 30f;
    private const float DefaultArrowOffset = 5f;
    private const float LargestArrowOffset = 50f;
    private const float DefaultFromRight = 30f;
    private const float LargestFromRight = 800f;
    private const float DefaultFromTop = 30f;
    private const float WholeScreen = 100f;
    private const float SmallestText = 12f;
    private const float DefaultText = 20f;
    private const float LargestText = 40f;
    private const float ShortestNotice = 3f;
    private const float DefaultNotice = 10f;
    private const float LongestNotice = 30f;
    private const int PairLength = 2;

    // [General]
    internal static ConfigEntry<bool> Enabled { get; private set; } // the whole mod, for this player

    // off (default): only the followed player keeps a health bar
    internal static ConfigEntry<bool> ShowHealthOfAllPlayers { get; private set; }
    internal static ConfigEntry<string> FollowedPlayer { get; private set; } // an action: hidden in the hub
    internal static ConfigEntry<KeyboardShortcut> ToggleKey { get; private set; }

    /// Gamepad combo (KydlCore D-177) for the same switch as ToggleKey. "None" = off.
    internal static KyPadCombo TogglePad { get; private set; }

    // ask the followed player to share their map position
    internal static ConfigEntry<bool> ForcePublicPosition { get; private set; }

    // others may follow this player and turn map sharing on
    internal static ConfigEntry<bool> AllowFollowAndShare { get; private set; }

    // [Server] the whole mod for everybody: only admins, decided by the server
    internal static ConfigEntry<bool> ModEnabled { get; private set; }

    // [Glow]
    internal static ConfigEntry<bool> GlowEnabled { get; private set; }
    internal static ConfigEntry<Color> GlowColor { get; private set; }
    internal static ConfigEntry<float> GlowIntensity { get; private set; }
    internal static ConfigEntry<float> GlowWidth { get; private set; }
    internal static ConfigEntry<bool> GlowThroughWalls { get; private set; }
    internal static ConfigEntry<bool> AllowGlowAtAnyDistance { get; private set; }
    internal static ConfigEntry<float> GlowMaxDistance { get; private set; }

    // the glow stops where the arrow starts
    internal static ConfigEntry<bool> SyncRanges { get; private set; }

    // [Arrow]
    internal static ConfigEntry<bool> ArrowEnabled { get; private set; }
    internal static ConfigEntry<bool> ArrowFollowGlowColor { get; private set; }
    internal static ConfigEntry<Color> ArrowColor { get; private set; }
    internal static ConfigEntry<float> ArrowMinDistance { get; private set; }
    internal static ConfigEntry<float> ArrowHeight { get; private set; }
    internal static ConfigEntry<float> ArrowSize { get; private set; }
    internal static ConfigEntry<bool> ArrowSeeThrough { get; private set; }
    internal static ConfigEntry<float> ArrowOffset { get; private set; }
    internal static ConfigEntry<bool> ArrowFollowVertical { get; private set; }

    // [Notifications] (right side of the screen)
    internal static ConfigEntry<bool> NotifyPortals { get; private set; }
    internal static ConfigEntry<float> NotifyOffsetX { get; private set; } // pixels from the right edge
    internal static ConfigEntry<float> NotifyOffsetY { get; private set; } // percent of the height, from the top
    internal static ConfigEntry<float> NotifyFontSize { get; private set; }
    internal static ConfigEntry<float> NotifyDuration { get; private set; }

    // [DebugLog]
    internal static ConfigEntry<bool> DebugLog { get; private set; }

    /// Is the mod switched on ([General] EnableMod)? Off = inert: no effects.
    internal static bool On => Enabled == null || Enabled.Value;

    /// <summary>False when the server admin switched the mod off.</summary>
    internal static bool ModActive => ModEnabled == null || ModEnabled.Value;

    /// <summary>
    ///     True when the mod works for THIS player: the server admin has not switched it off AND the player's own
    ///     EnableMod is on.
    /// </summary>
    internal static bool Active => ModActive && On;

    /// <summary>True for single-player / host / server admins (can change the server setting).</summary>
    internal static bool IsAdmin
    {
        get
        {
            bool admin = ModSync.Sync == null || ModSync.Sync.IsAdmin;
            if (RuleLog.IsOn())
            {
                ModLog.Every("ModSettings.IsAdmin", RuleLog.StatusSeconds, $"ModSettings.IsAdmin: " +
                                                                           $"sync={ModSync.Sync != null} -> {admin}");
            }

            return admin;
        }
    }

    /// <summary>
    ///     True when this game is the authority for server-only settings: a dedicated server, the host / a
    ///     single-player world, or the main menu. False on a client connected to somebody else's server: its value
    ///     comes from that server and must not be saved here.
    /// </summary>
    internal static bool OwnsServerSettings
    {
        get
        {
            ZNet z = ZNet.instance;
            return z == null || z.IsServer();
        }
    }

    /// The gate of one feature (IFeature.IsEnabled): EnableMod AND its own [&lt;Feature&gt;] Enable. Read at call time,
    /// never cached.
    internal static bool FeatureOn(ConfigEntry<bool> ownEnable)
    {
        bool on = On && (ownEnable == null || ownEnable.Value);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.FeatureOn", RuleLog.StatusSeconds,
                $"ModSettings.FeatureOn: returns {on} for {ownEnable?.Definition}");
        }

        return on;
    }

    // ---- ranges (glow stops / arrow starts) ----

    internal static float GlowRange()
    {
        float range = Mathf.Clamp(GlowMaxDistance.Value, RangeMin, RangeMax);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.GlowRange", RuleLog.StatusSeconds, $"ModSettings.GlowRange: returns {range}");
        }

        return range;
    }

    internal static float ArrowRange()
    {
        float range = SyncRanges.Value ? GlowRange() : Mathf.Clamp(ArrowMinDistance.Value, RangeMin, RangeMax);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.ArrowRange", RuleLog.StatusSeconds,
                $"ModSettings.ArrowRange: returns {range}, same as the glow={SyncRanges.Value}");
        }

        return range;
    }

    /// <summary>Glow intensity, always clamped to [GlowIntensityMin, GlowIntensityMax].</summary>
    internal static float GetGlowIntensity()
    {
        float intensity = Mathf.Clamp(GlowIntensity.Value, GlowIntensityMin, GlowIntensityMax);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.GetGlowIntensity", RuleLog.StatusSeconds, $"ModSettings.GetGlowIntensity: " +
                $"returns {intensity}");
        }

        return intensity;
    }

    /// <summary>
    ///     Writes the config to disk now (the hub writes on every change; this is for code paths that set values
    ///     themselves).
    /// </summary>
    internal static void SaveAll()
    {
        try
        {
            Plugin.Instance.Config.Save();
            ModLog.Verbose($"ModSettings: config saved to {Plugin.Instance.Config.ConfigFilePath}");
        }
        catch (IOException e)
        {
            ModLog.Error("ModSettings: saving the config failed: " + e.Message);
        }
    }

    private static void SyncArrowRangeToGlow()
    {
        if (SyncRanges.Value)
        {
            ArrowMinDistance.Value = Mathf.Round(GlowRange());
        }

        ModLog.Verbose($"ModSettings.SyncArrowRangeToGlow: same={SyncRanges.Value}, arrow {ArrowMinDistance.Value} m");
    }

    /// <summary>
    ///     Takes over the settings file of the earlier mod id (kydldev.FocusFollowedPlayer.cfg) when this mod has none
    ///     yet. Expected outcome: true when it was copied.
    /// </summary>
    private static bool ImportOldFile(ConfigFile c)
    {
        try
        {
            string old = Path.Combine(Paths.ConfigPath, "kydldev.FocusFollowedPlayer.cfg");
            if (File.Exists(c.ConfigFilePath) || !File.Exists(old))
            {
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"ModSettings.ImportOldFile: returns false - inputs (c={c})");
                }

                return false;
            }

            File.Copy(old, c.ConfigFilePath);
            c.Reload();
            bool copied = File.Exists(c.ConfigFilePath);
            ModLog.Info($"Config: the settings of {old} were taken over into {c.ConfigFilePath} (copied={copied})");
            return copied;
        }
        catch (IOException e)
        {
            ModLog.Warn("Config: taking over the old settings file failed: " + e.Message);
            return false;
        }
    }

    private static ConfigDescription Range(string description, float min, float max)
    {
        var range = new ConfigDescription(description, new AcceptableValueRange<float>(min, max));
        ModLog.Verbose($"ModSettings.Range: returns {min} to {max}");
        return range;
    }

    /// The value the player had in an entry that moved (still in the file as an orphan before DropRemoved deletes it):
    /// the first of the given (section, key, section, key, ...) pairs that holds a bool; true when there is none.
    private static bool Old(ConfigFile c, params string[] sectionAndKey)
    {
        IDictionary orphans = ConfigMigration.Orphans(c);
        bool old = true;
        for (int i = 0; orphans != null && i + 1 < sectionAndKey.Length; i += PairLength)
        {
            var place = new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]);
            if (orphans.Contains(place) && bool.TryParse((orphans[place] as string ?? "").Trim(), out bool value))
            {
                old = value;
                break;
            }
        }

        ModLog.Verbose($"ModSettings.Old: returns {old} for {string.Join(" ", sectionAndKey)}");
        return old;
    }

    /// Expected outcome: every player entry is bound (returns that check).
    internal static bool Bind(ConfigFile c)
    {
        ImportOldFile(c);
        // before the first Bind: every Bind saves the file with what BepInEx parsed
        string[] savedLines = ConfigTools.Capture(c);
        BindGeneral(c);
        BindGlow(c);
        BindArrow(c);
        BindNotifications(c);
        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
            "while playing normally.");
        MoveOldValues(c);
        ConfigTools.ApplyCommaFix(c, savedLines); // after every Bind: "3,5" typed by hand means 3.5, not 35
        ConfigTools.DropRemoved(c);

        // every player needs this exact version; the [Server] admin setting is decided by the server
        int shared = ModSync.ShareAdminOnly(c);

        // While both use one distance the stored arrow value follows it, so switching that off later does not bring
        // back an old distance.
        SyncRanges.SettingChanged += (o, e) => SyncArrowRangeToGlow();
        GlowMaxDistance.SettingChanged += (o, e) => SyncArrowRangeToGlow();
        Enabled.SettingChanged += (s, e) => ModLog.Info($"Config: Enable Mod = {Enabled.Value} (off: no effects)");
        bool bound = Enabled != null && DebugLog != null;
        ModLog.Verbose($"ModSettings.Bind: returns {bound}, {shared} setting(s) decided by the server, everyone " +
                       $"needs {Plugin.ModVersion}");
        return bound;
    }

    private static void BindGeneral(ConfigFile c)
    {
        Enabled = c.Bind("General", "Enable Mod", Old(c, "General", "Enable mod", "General", "EnableAll"),
            ConfigOrder.First("Turns the whole mod on/off for you: no health bar hiding, no glow, no arrow, you " +
                              "cannot follow anybody and nobody can follow you (follow requests are answered with " +
                              "'does not allow being followed')."));
        ShowHealthOfAllPlayers = c.Bind("General", "ShowHealthOfAllPlayers", false,
            "OFF (default): while you follow somebody, the health bars of all OTHER players are hidden. ON: the " +
            "health bars of all players are shown as usual.");
        FollowedPlayer = c.Bind("General", "FollowedPlayer", "",
            new ConfigDescription("Name of the followed player. Empty = nobody followed, nothing hidden. Set it with " +
                                  "the Players tab of the KY hub.", null,
                new ConfigurationManagerAttributes { Browsable = false }));
        ToggleKey = c.Bind("General", "ToggleKey", new KeyboardShortcut(KeyCode.F8),
            "Turn the mod on/off for you (same as EnableMod).");
        TogglePad = KyPadCombo.Bind(c, "General", "TogglePad", "JoyLTrigger+JoyLBumper+JoyButtonX",
            "Turns the mod on/off for you (same as ToggleKey)");
        ForcePublicPosition = c.Bind("General", "ForcePublicPosition", true,
            "Ask the followed player (must have this mod) to turn their map position sharing ON.");
        AllowFollowAndShare = c.Bind("General", "AllowFollowAndShare", true,
            "ON: other players can follow you and turn ON your map position sharing. OFF: nobody can follow you, " +
            "your map position is never forced.");

        ModEnabled = c.Bind("Server", "Active for everyone", Old(c, "Server", "Enable"),
            new ConfigDescription("Server admin setting: turns the whole mod off/on for every player on the server. " +
                                  "Only admins can change it; it is only saved on the server. [Synced with Server]",
                null, new ConfigurationManagerAttributes { IsAdminOnly = true }));

        ModLog.Verbose($"ModSettings.BindGeneral: on={Enabled.Value}, for everyone={ModEnabled.Value}");
    }

    private static void BindGlow(ConfigFile c)
    {
        GlowEnabled = c.Bind("General", "Enable Glow", Old(c, "General", "Enable Glow", "Glow", "Enable"), "Glowing " +
            "outline around the followed player.");
        GlowColor = c.Bind("Glow", "Color", new Color(0f, 1f, 1f, 1f),
            new ConfigDescription("Outline color (any). In the config file: RGBA hex, e.g. 00FFFFFF. In the F1 menu: " +
                                  "a colour box, a hex box (#RRGGBB) and Red / Green / Blue sliders, synced both ways.",
                null, new ConfigurationManagerAttributes { CustomDrawer = ColorDrawer.Draw }));
        GlowIntensity = c.Bind("Glow", "Intensity", GlowIntensityDefault, Range("Brightness multiplier of the glow " +
            "and arrow (0.1 - 1, default 0.5).", GlowIntensityMin, GlowIntensityMax));
        GlowWidth = c.Bind("Glow", "WidthPixels", DefaultGlowWidth,
            Range("Outline thickness in screen pixels.", SmallestGlowWidth, LargestGlowWidth));
        GlowThroughWalls = c.Bind("Glow", "ThroughWalls", true, "Visible through terrain and objects.");
        AllowGlowAtAnyDistance = c.Bind("Glow", "AllowGlowAtAnyDistance", false,
            "ON: the followed player glows at any distance (ignores MaxDistance and the sync setting). The arrow " +
            "still uses its own distance. The glow can only be drawn while the player is loaded in your game.");
        GlowMaxDistance = c.Bind("Glow", "MaxDistance", RangeDefault, Range("The glow is only shown up to this " +
                                                                            "distance (m). Further away the arrow " +
                                                                            "takes over. 25 - 200.",
            RangeMin, RangeMax));
        SyncRanges = c.Bind("Glow", "SyncWithArrow", true,
            "ON: the glow stops exactly where the arrow starts (one shared distance). OFF: glow and arrow each use " +
            "their own distance.");

        ModLog.Verbose($"ModSettings.BindGlow: on={GlowEnabled.Value}, up to {GlowMaxDistance.Value} m");
    }

    private static void BindArrow(ConfigFile c)
    {
        ArrowEnabled = c.Bind("General", "Enable Arrow", Old(c, "General", "Enable Arrow", "Arrow", "Enable"), "Arrow" +
            " pointing to the followed player when far away.");
        ArrowFollowGlowColor = c.Bind("Arrow", "UseGlowColor", true,
            "ON: the arrow uses the glow color. OFF: it uses Arrow > Color. The glow Intensity setting is applied to " +
            "the arrow in both cases.");
        ArrowColor = c.Bind("Arrow", "Color", new Color(1f, 0.5f, 0f, 1f),
            new ConfigDescription("Arrow color when UseGlowColor is false. In the config file: RGBA hex. In the F1 " +
                                  "menu: a colour box, a hex box (#RRGGBB) and Red / Green / Blue sliders, synced " +
                                  "both ways.",
                null, new ConfigurationManagerAttributes { CustomDrawer = ColorDrawer.Draw }));
        ArrowMinDistance = c.Bind("Arrow", "MinDistance", RangeDefault, Range("Arrow only shows beyond this distance " +
                                                                              "(m). 25 - 200.", RangeMin, RangeMax));
        ArrowSize = c.Bind("Arrow", "Size", 1f,
            Range("Arrow size. 1 = full (default) size, 0.5 = half size.", SmallestArrow, 1f));
        ArrowSeeThrough = c.Bind("Arrow", "ArrowSeeThrough", false, "ON: only a thin border of the arrow is drawn, " +
                                                                    "the inside is see-through. Color and intensity " +
                                                                    "are unchanged.");
        ArrowHeight = c.Bind("Arrow", "HeightAboveGround", DefaultArrowHeight,
            Range("Hover height above ground (m).", 0f, LargestArrowHeight));
        ArrowFollowVertical = c.Bind("Arrow", "FollowVertical", true, "Tilt the arrow up/down toward the target " +
                                                                      "(e.g. target high in the air or far below).");
        ArrowOffset = c.Bind("Arrow", "DistanceFromPlayer", DefaultArrowOffset,
            Range("How far from you, toward the target (m).", 0f, LargestArrowOffset));

        ModLog.Verbose($"ModSettings.BindArrow: on={ArrowEnabled.Value}, from {ArrowMinDistance.Value} m");
    }

    private static void BindNotifications(ConfigFile c)
    {
        NotifyPortals = c.Bind("General", "Enable Notifications", Old(c, "General", "Enable Notifications", "Notifica" +
                "tions", "Enable"),
            "Show a text on the right side of the screen when the followed player takes a portal (needs this mod on " +
            "their side).");
        NotifyOffsetX = c.Bind("Notifications", "DistanceFromRightEdge", DefaultFromRight,
            Range("Distance of the notification text from the right screen edge, in pixels.", 0f, LargestFromRight));
        NotifyOffsetY = c.Bind("Notifications", "HeightOnScreen", DefaultFromTop,
            Range("Vertical position of the notification text, in % of the screen height from the top.", 0f,
                WholeScreen));
        NotifyFontSize = c.Bind("Notifications", "TextSize", DefaultText,
            Range("Notification text size.", SmallestText, LargestText));
        NotifyDuration = c.Bind("Notifications", "ShowSeconds", DefaultNotice,
            Range("How long a notification stays on screen (seconds).", ShortestNotice, LongestNotice));
        ModLog.Verbose($"ModSettings.BindNotifications: on={NotifyPortals.Value}, {NotifyDuration.Value} s");
    }

    /// Values of the earlier mod id's file that moved to another section or key.
    private static void MoveOldValues(ConfigFile c)
    {
        ConfigMigration.Move(c, "General", "Enabled", Enabled);
        ConfigMigration.Move(c, "Server", "ModEnabled", ModEnabled);
        ConfigMigration.Move(c, "Hotkeys", "Toggle", ToggleKey);
        ConfigMigration.Move(c, "Arrow", "ForcePublicPosition", ForcePublicPosition);
        ConfigMigration.Move(c, "Privacy", "AllowFollowAndShare", AllowFollowAndShare);
        ConfigMigration.Move(c, "Glow", "Enabled", GlowEnabled);
        ConfigMigration.Move(c, "Range", "SyncActivationPoint", SyncRanges);
        ConfigMigration.Move(c, "Arrow", "Enabled", ArrowEnabled);
        ConfigMigration.Move(c, "Notifications", "PortalEnabled", NotifyPortals);
        ConfigMigration.Move(c, "Logging", "Verbose", DebugLog);
        ModLog.Verbose($"ModSettings.MoveOldValues: file {c.ConfigFilePath}");
    }
}
