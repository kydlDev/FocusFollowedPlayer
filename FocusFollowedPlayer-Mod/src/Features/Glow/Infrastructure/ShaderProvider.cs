using System;
using System.IO;
using System.Reflection;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using UnityEngine;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Glow;

/// <summary>Loads the asset bundle once; shared by glow, arrow and menu.</summary>
public static class ShaderProvider
{
    // Expected asset paths INSIDE the bundle (must match the Unity project, see README).
    private const string ShaderAsset = "Assets/FocusFollowedPlayer/FocusFollowedPlayerOutline.shader";

    // Embedded resource name (csproj LogicalName) and the bundle file name next to the dll (fallback).
    private const string ResourceName = "focusfollowedplayer";
    private const string BundleFileName = "focusfollowedplayer";

    private static AssetBundle _bundle;
    private static Shader _shader;
    private static bool _bundleTried;
    private static bool _shaderTried;

    public static AssetBundle EnsureBundle()
    {
        if (_bundle != null || _bundleTried) { var returnedAt30 = _bundle; if (RuleLog.IsOn() && ModLog.IsDue("ShaderProvider.EnsureBundle:30", 2d)) ModLog.Every("ShaderProvider.EnsureBundle:30", 2d, $"ShaderProvider.EnsureBundle: returns {returnedAt30} (line 30) - when _bundle != null || _bundleTried: _bundle={_bundle}, _bundleTried={_bundleTried}"); return returnedAt30; }
        _bundleTried = true;

        try
        {
            FFLog.Verbose("ShaderProvider: loading asset bundle (embedded resource '" + ResourceName + "')");

            byte[] data = null;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            {
                if (s != null)
                {
                    data = new byte[s.Length];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int n = s.Read(data, read, data.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    FFLog.Verbose("ShaderProvider: embedded resource found, " + read + "/" + data.Length + " bytes read");
                }
            }

            if (data != null)
            {
                _bundle = AssetBundle.LoadFromMemory(data);
                if (_bundle == null)
                    FFLog.Error("ShaderProvider: AssetBundle.LoadFromMemory returned null " +
                        "(corrupt bundle, wrong Unity version, or a bundle with the same name is already loaded).");
            }
            else
            {
                FFLog.Warn("ShaderProvider: embedded resource '" + ResourceName + "' not found. " +
                    "Available resources: [" + string.Join(", ", Assembly.GetExecutingAssembly().GetManifestResourceNames()) + "]");

                var dir = Path.GetDirectoryName(Plugin.Instance.Info.Location) ?? "";
                var path = Path.Combine(dir, BundleFileName);
                if (File.Exists(path))
                {
                    FFLog.Verbose("ShaderProvider: loading bundle from file " + path);
                    _bundle = AssetBundle.LoadFromFile(path);
                    if (_bundle == null) FFLog.Error("ShaderProvider: AssetBundle.LoadFromFile returned null for " + path);
                }
                else
                {
                    FFLog.Error("ShaderProvider: no bundle found (looked for embedded '" + ResourceName + "' and file '" + path + "').");
                }
            }

            if (_bundle != null)
            {
                var names = _bundle.GetAllAssetNames();
                FFLog.Verbose("ShaderProvider: bundle '" + _bundle.name + "' loaded, " + names.Length + " asset(s):");
                foreach (var n in names) FFLog.Verbose("ShaderProvider:   asset: " + n);
            }
        }
        catch (Exception ex)
        {
            if (ModLog.IsDue("ShaderProvider.catch:86", 5d)) ModLog.Every("ShaderProvider.catch:86", 5d, $"ShaderProvider: caught {ex.GetType().FullName}: {ex.Message} (line 86) - the step is skipped this time and tried again later");
            FFLog.Error("ShaderProvider.EnsureBundle failed", ex);
        }
        { var returnedAt91 = _bundle; if (RuleLog.IsOn() && ModLog.IsDue("ShaderProvider.EnsureBundle:91", 2d)) ModLog.Every("ShaderProvider.EnsureBundle:91", 2d, $"ShaderProvider.EnsureBundle: returns {returnedAt91} (line 91)"); return returnedAt91; }
    }

    /// <summary>
    /// Resolves an expected asset path to the real one inside the bundle.
    /// Order: exact (case-insensitive) match, then same file name in any folder. Null if missing.
    /// </summary>
    private static string ResolvePath(AssetBundle b, string expected)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("ShaderProvider.ResolvePath", 2d)) ModLog.Every("ShaderProvider.ResolvePath", 2d, $"ShaderProvider.ResolvePath(b={b}, expected={expected})");
        var names = b.GetAllAssetNames();
        var want = expected.Replace('\\', '/').ToLowerInvariant();

        foreach (var n in names)
            if (n.ToLowerInvariant() == want) { var returnedAt105 = n; if (RuleLog.IsOn() && ModLog.IsDue("ShaderProvider.ResolvePath:105", 2d)) ModLog.Every("ShaderProvider.ResolvePath:105", 2d, $"ShaderProvider.ResolvePath: returns {returnedAt105} (line 105) - when n.ToLowerInvariant() == want: want={want}"); return returnedAt105; }

        var file = Path.GetFileName(want);
        foreach (var n in names)
            if (Path.GetFileName(n.ToLowerInvariant()) == file)
            {
                FFLog.Warn("ShaderProvider: asset '" + expected + "' not at expected path, using '" + n +
                    "'. Rename/move it in the Unity project (see README) and rebuild the bundle.");
                { var returnedAt113 = n; if (RuleLog.IsOn() && ModLog.IsDue("ShaderProvider.ResolvePath:113", 2d)) ModLog.Every("ShaderProvider.ResolvePath:113", 2d, $"ShaderProvider.ResolvePath: returns {returnedAt113} (line 113)"); return returnedAt113; }
            }
        { if (RuleLog.IsOn() && ModLog.IsDue("ShaderProvider.ResolvePath:115", 2d)) ModLog.Every("ShaderProvider.ResolvePath:115", 2d, $"ShaderProvider.ResolvePath: returns null (line 115) - inputs (b={b}, expected={expected})"); return null; }
    }

    /// <summary>Optional asset from the bundle (null if missing).</summary>
    public static T LoadOptional<T>(string path) where T : UnityEngine.Object
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ShaderProvider.LoadOptional(path={path})");
        try
        {
            var b = EnsureBundle();
            if (b == null) { if (RuleLog.IsOn()) ModLog.Verbose($"ShaderProvider.LoadOptional: returns null (line 125) - inputs (path={path})"); return null; }

            var real = ResolvePath(b, path);
            if (real == null)
            {
                FFLog.Verbose("ShaderProvider: optional asset '" + path + "' (" + typeof(T).Name + ") is not in the bundle");
                { if (RuleLog.IsOn()) ModLog.Verbose($"ShaderProvider.LoadOptional: returns null (line 131) - inputs (path={path})"); return null; }
            }

            var asset = b.LoadAsset<T>(real);
            FFLog.Verbose("ShaderProvider: optional asset '" + real + "' (" + typeof(T).Name + ") -> " + (asset != null ? "loaded" : "FAILED to load"));
            { var returnedAt136 = asset; if (RuleLog.IsOn()) ModLog.Verbose($"ShaderProvider.LoadOptional: returns {returnedAt136} (line 136)"); return returnedAt136; }
        }
        catch (Exception ex)
        {
            if (ModLog.IsDue("ShaderProvider.catch:138", 5d)) ModLog.Every("ShaderProvider.catch:138", 5d, $"ShaderProvider: caught {ex.GetType().FullName}: {ex.Message} (line 138) - the step is skipped this time and tried again later");
            FFLog.Error("ShaderProvider.LoadOptional('" + path + "') failed", ex);
            { if (RuleLog.IsOn()) ModLog.Verbose($"ShaderProvider.LoadOptional: returns null (line 141) - inputs (path={path})"); return null; }
        }
    }

    public static Shader Get()
    {
        if (_shader != null) { var returnedAt148 = _shader; if (RuleLog.IsOn() && ModLog.IsDue("ShaderProvider.Get:148", 2d)) ModLog.Every("ShaderProvider.Get:148", 2d, $"ShaderProvider.Get: returns {returnedAt148} (line 148) - when _shader != null: _shader={_shader}"); return returnedAt148; }
        if (_shaderTried) { if (RuleLog.IsOn() && ModLog.IsDue("ShaderProvider.Get:149", 2d)) ModLog.Every("ShaderProvider.Get:149", 2d, $"ShaderProvider.Get: returns null (line 149) - when _shaderTried: _shaderTried={(_shaderTried)}"); return null; }
        _shaderTried = true;

        try
        {
            var b = EnsureBundle();
            if (b != null)
            {
                var real = ResolvePath(b, ShaderAsset);
                if (real != null) _shader = b.LoadAsset<Shader>(real);

                if (_shader == null)
                {
                    var all = b.LoadAllAssets<Shader>();
                    FFLog.Warn("ShaderProvider: shader '" + ShaderAsset + "' not found by path; shaders in bundle: " + all.Length);
                    if (all.Length > 0) _shader = all[0];
                }
            }

            if (_shader == null)
                FFLog.Error("Outline shader not found. Build the Unity asset bundle (see README) and rebuild the plugin.");
            else
                FFLog.Verbose("ShaderProvider: shader ready: '" + _shader.name + "' (supported=" + _shader.isSupported + ")");
        }
        catch (Exception ex)
        {
            if (ModLog.IsDue("ShaderProvider.catch:173", 5d)) ModLog.Every("ShaderProvider.catch:173", 5d, $"ShaderProvider: caught {ex.GetType().FullName}: {ex.Message} (line 173) - the step is skipped this time and tried again later");
            FFLog.Error("ShaderProvider.Get failed", ex);
        }
        { var returnedAt177 = _shader; if (RuleLog.IsOn() && ModLog.IsDue("ShaderProvider.Get:177", 2d)) ModLog.Every("ShaderProvider.Get:177", 2d, $"ShaderProvider.Get: returns {returnedAt177} (line 177)"); return returnedAt177; }
    }

    public static void Unload()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ShaderProvider.Unload() - bundle={(_bundle != null)}, shader={(_shader != null)}");
        FFLog.Verbose("ShaderProvider: unloading bundle");
        if (_bundle != null) _bundle.Unload(false);
        _bundle = null;
        _shader = null;
    }
}
