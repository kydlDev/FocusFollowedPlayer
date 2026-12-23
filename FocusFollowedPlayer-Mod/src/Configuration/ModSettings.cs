using System.Collections;
using System.IO;
using System.Reflection;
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
    public const float GlowIntensityMin = 0.1f;

    public const float GlowIntensityMax = 1f;
    public const float GlowIntensityDefault = 0.5f;

    /// <summary>Glow / arrow activation distance limits (m), default 100.</summary>
    public const float RangeMin = 25f;

    public const float RangeMax = 200f;
    public const float RangeDefault = 100f;

    // [General]
    public static ConfigEntry<bool> Enabled;

    // [General] EnableMod: the master switch of the mod for THIS player
    public static ConfigEntry<bool> ShowHealthOfAllPlayers;

    // OFF (default): only the followed player keeps a health bar
    public static ConfigEntry<string> FollowedPlayer; // an action, not a setting: hidden in the hub
    public static ConfigEntry<KeyboardShortcut> ToggleKey;

    /// Gamepad combo (KydlCore D-177) for the same switch as ToggleKey. "None" = off.
    public static KyPadCombo TogglePad;

    public static ConfigEntry<bool> ForcePublicPosition; // ask the followed player to share their map position

    public static ConfigEntry<bool> AllowFollowAndShare; // let others follow me / force my map position on

    // [Server]
    public static ConfigEntry<bool> ModEnabled;

    // [Server] Enable: server admin, whole mod on/off for everybody (admin only, synced) [Glow]
    public static ConfigEntry<bool> GlowEnabled;
    public static ConfigEntry<Color> GlowColor;
    public static ConfigEntry<float> GlowIntensity;
    public static ConfigEntry<float> GlowWidth;
    public static ConfigEntry<bool> GlowThroughWalls;
    public static ConfigEntry<bool> AllowGlowAtAnyDistance;
    public static ConfigEntry<float> GlowMaxDistance;

    public static ConfigEntry<bool> SyncRanges;

    // [Glow] SyncWithArrow: the glow stops where the arrow starts [Arrow]
    public static ConfigEntry<bool> ArrowEnabled;
    public static ConfigEntry<bool> ArrowFollowGlowColor;
    public static ConfigEntry<Color> ArrowColor;
    public static ConfigEntry<float> ArrowMinDistance;
    public static ConfigEntry<float> ArrowHeight;
    public static ConfigEntry<float> ArrowSize;
    public static ConfigEntry<bool> ArrowSeeThrough;
    public static ConfigEntry<float> ArrowOffset;

    public static ConfigEntry<bool> ArrowFollowVertical;

    // [Notifications] (right side of the screen)
    public static ConfigEntry<bool> NotifyPortals;
    public static ConfigEntry<float> NotifyOffsetX; // px from the right screen edge
    public static ConfigEntry<float> NotifyOffsetY; // % of the screen height from the top
    public static ConfigEntry<float> NotifyFontSize;

    public static ConfigEntry<float> NotifyDuration;

    // [DebugLog]
    public static ConfigEntry<bool> DebugLog;

    /// Is the mod switched on ([General] EnableMod)? Off = inert: no effects.
    public static bool On => Enabled == null || Enabled.Value;

    /// <summary>False when the server admin switched the mod off.</summary>
    public static bool ModActive => ModEnabled == null || ModEnabled.Value;

    /// <summary>
    ///     True when the mod works for THIS player: the server admin has not switched it off AND the player's own
    ///     EnableMod is on.
    /// </summary>
    public static bool Active => ModActive && On;

    /// <summary>True for single-player / host / server admins (can change the server setting).</summary>
    public static bool IsAdmin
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
    public static bool OwnsServerSettings
    {
        get
        {
            ZNet z = ZNet.instance;
            return z == null || z.IsServer();
        }
    }

    /// The gate of one feature (IFeature.IsEnabled): EnableMod AND its own [&lt;Feature&gt;] Enable. Read at call time,
    /// never cached.
    public static bool FeatureOn(ConfigEntry<bool> ownEnable)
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

    public static float GlowRange()
    {
        float range = Mathf.Clamp(GlowMaxDistance.Value, RangeMin, RangeMax);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.GlowRange", RuleLog.StatusSeconds, $"ModSettings.GlowRange: returns {range}");
        }

        return range;
    }

    public static float ArrowRange()
    {
        if (SyncRanges.Value)
        {
            float arrowRange = GlowRange();
            if (RuleLog.IsOn())
            {
                ModLog.Every("ModSettings.ArrowRange:109", RuleLog.StatusSeconds, $"ModSettings.ArrowRange: returns " +
                    $"{arrowRange} - when SyncRanges.Value: SyncRanges.Value={SyncRanges.Value}");
            }

            return arrowRange;
        }

        float arrowRangeResult = Mathf.Clamp(ArrowMinDistance.Value, RangeMin, RangeMax);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ModSettings.ArrowRange:110", RuleLog.StatusSeconds, $"ModSettings.ArrowRange: returns " +
                                                                              $"{arrowRangeResult}");
        }

        return arrowRangeResult;
    }

    /// <summary>Glow intensity, always clamped to [GlowIntensityMin, GlowIntensityMax].</summary>
    public static float GetGlowIntensity()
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
    public static void SaveAll()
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
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.SyncArrowRangeToGlow() - sync={SyncRanges != null && SyncRanges.Value}, " +
                           $"glow={(GlowMaxDistance == null ? "<none>" : GlowMaxDistance.Value.ToString())} m");
        }

        if (SyncRanges == null || ArrowMinDistance == null || GlowMaxDistance == null || !SyncRanges.Value)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Verbose($"ModSettings.SyncArrowRangeToGlow: returns - when SyncRanges == null || " +
                               $"ArrowMinDistance == null || GlowMaxDistance == null || !Sy: " +
                               $"SyncRanges={SyncRanges}, ArrowMinDistance={ArrowMinDistance}, " +
                               $"GlowMaxDistance={GlowMaxDistance}");
            }

            return;
        }

        ArrowMinDistance.Value = Mathf.Round(Mathf.Clamp(GlowMaxDistance.Value, RangeMin, RangeMax));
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

    private static ConfigDescription Range(string text, float min, float max)
    {
        var range = new ConfigDescription(text, new AcceptableValueRange<float>(min, max));
        ModLog.Verbose($"ModSettings.Range: returns {min} to {max}");
        return range;
    }

    /// The value the player had in an entry that moved (still in the file as an orphan before DropRemoved deletes it):
    /// the first of the given (section, key, section, key, ...) pairs that holds a bool; true when there is none.
    private static bool Old(ConfigFile c, params string[] sectionAndKey)
    {
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Old(c={c})");
        }

        // OrphanedEntries is not a public member of every BepInEx 5 build (ConfigTools.DropRemoved reaches it the same
        // way)
        PropertyInfo orphans = typeof(ConfigFile).GetProperty("OrphanedEntries",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        IDictionary dict = orphans != null ? orphans.GetValue(c, null) as IDictionary : null;
        for (int i = 0; dict != null && i + 1 < sectionAndKey.Length; i += 2)
        {
            var def = new ConfigDefinition(sectionAndKey[i], sectionAndKey[i + 1]);
            bool b;
            if (dict.Contains(def) && bool.TryParse((dict[def] as string ?? "").Trim(), out b))
            {
                bool oldResult = b;
                if (RuleLog.IsOn())
                {
                    ModLog.Verbose($"ModSettings.Old: returns {oldResult}");
                }

                return oldResult;
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"ModSettings.Old: returns true - inputs (c={c})");
        }

        return true;
    }

    /// Expected outcome: every player entry is bound (returns that check).
    public static bool Bind(ConfigFile c)
    {
        ImportOldFile(c);
        string[] savedLines = ConfigTools.Capture(c);
        // before the first Bind: every Bind saves the file with what BepInEx parsed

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

        GlowEnabled = c.Bind("General", "Enable Glow", Old(c, "General", "Enable Glow", "Glow", "Enable"), "Glowing " +
            "outline around the followed player.");
        GlowColor = c.Bind("Glow", "Color", new Color(0f, 1f, 1f, 1f),
            new ConfigDescription("Outline color (any). In the config file: RGBA hex, e.g. 00FFFFFF. In the F1 menu: " +
                                  "a colour box, a hex box (#RRGGBB) and Red / Green / Blue sliders, synced both ways.",
                null, new ConfigurationManagerAttributes { CustomDrawer = ColorDrawer.Draw }));
        GlowIntensity = c.Bind("Glow", "Intensity", GlowIntensityDefault, Range("Brightness multiplier of the glow " +
            "and arrow (0.1 - 1, default 0.5).", GlowIntensityMin, GlowIntensityMax));
        GlowWidth = c.Bind("Glow", "WidthPixels", 2f, Range("Outline thickness in screen pixels.", 0.5f, 12f));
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
        ArrowSize = c.Bind("Arrow", "Size", 1f, Range("Arrow size. 1 = full (default) size, 0.5 = half " +
                                                      "size.", 0.5f, 1f));
        ArrowSeeThrough = c.Bind("Arrow", "ArrowSeeThrough", false, "ON: only a thin border of the arrow is drawn, " +
                                                                    "the inside is see-through. Color and intensity " +
                                                                    "are unchanged.");
        ArrowHeight = c.Bind("Arrow", "HeightAboveGround", 3f, Range("Hover height above ground (m).", 0f, 30f));
        ArrowFollowVertical = c.Bind("Arrow", "FollowVertical", true, "Tilt the arrow up/down toward the target " +
                                                                      "(e.g. target high in the air or far below).");
        ArrowOffset = c.Bind("Arrow", "DistanceFromPlayer", 5f, Range("How far from you, toward the target " +
                                                                      "(m).", 0f, 50f));

        NotifyPortals = c.Bind("General", "Enable Notifications", Old(c, "General", "Enable Notifications", "Notifica" +
                "tions", "Enable"),
            "Show a text on the right side of the screen when the followed player takes a portal (needs this mod on " +
            "their side).");
        NotifyOffsetX = c.Bind("Notifications", "DistanceFromRightEdge", 30f, Range("Distance of the notification " +
            "text from the right screen edge, in pixels.", 0f, 800f));
        NotifyOffsetY = c.Bind("Notifications", "HeightOnScreen", 30f, Range("Vertical position of the notification " +
                                                                             "text, in % of the screen height from " +
                                                                             "the top.",
            0f, 100f));
        NotifyFontSize = c.Bind("Notifications", "TextSize", 20f, Range("Notification text size.", 12f, 40f));
        NotifyDuration = c.Bind("Notifications", "ShowSeconds", 10f, Range("How long a notification stays on screen " +
                                                                           "(seconds).", 3f, 30f));

        DebugLog = c.Bind("DebugLog", "Enable", false,
            "Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off " +
            "while playing normally.");

        // values of the earlier mod id's file that moved to another section / key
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

        ConfigTools.ApplyCommaFix(c, savedLines); // after every Bind: "3,5" typed by hand means 3.5, not 35
        ConfigTools.DropRemoved(c);

        // Network (KydlCore 1.2.0): every player needs this exact version; the [Server] admin setting is decided by the
        // server.
        int shared = ModSync.ShareAdminOnly(c);
        ModLog.Verbose($"ModSettings.Bind: network check registered (everyone {Plugin.ModVersion}), {shared} " +
                       $"admin-only setting(s) decided by the server");

        // While sync is ON the arrow range is the glow range; the stored arrow value follows it, so switching sync OFF
        // later does not bring back an old distance.
        SyncRanges.SettingChanged += (o, e) => SyncArrowRangeToGlow();
        GlowMaxDistance.SettingChanged += (o, e) => SyncArrowRangeToGlow();
        Enabled.SettingChanged += (s, e) => ModLog.Info("Config: EnableMod = " + Enabled.Value + (Enabled.Value
            ? ", the mod is on"
            : ", the mod is inert (no effects)"));
        ModLog.Verbose("Config: bound (EnableMod " + Enabled.Value + ", debug log " + DebugLog.Value + ")");
        return Enabled != null && DebugLog != null;
    }
}
