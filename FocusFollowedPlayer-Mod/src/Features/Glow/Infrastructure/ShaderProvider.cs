using System;
using System.IO;
using System.Reflection;
using UnityEngine;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;

namespace FocusFollowedPlayer.Glow
{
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
            if (_bundle != null || _bundleTried) return _bundle;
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
                FFLog.Error("ShaderProvider.EnsureBundle failed", ex);
            }
            return _bundle;
        }

        /// <summary>
        /// Resolves an expected asset path to the real one inside the bundle.
        /// Order: exact (case-insensitive) match, then same file name in any folder. Null if missing.
        /// </summary>
        private static string ResolvePath(AssetBundle b, string expected)
        {
            var names = b.GetAllAssetNames();
            var want = expected.Replace('\\', '/').ToLowerInvariant();

            foreach (var n in names)
                if (n.ToLowerInvariant() == want) return n;

            var file = Path.GetFileName(want);
            foreach (var n in names)
                if (Path.GetFileName(n.ToLowerInvariant()) == file)
                {
                    FFLog.Warn("ShaderProvider: asset '" + expected + "' not at expected path, using '" + n +
                        "'. Rename/move it in the Unity project (see README) and rebuild the bundle.");
                    return n;
                }
            return null;
        }

        /// <summary>Optional asset from the bundle (null if missing).</summary>
        public static T LoadOptional<T>(string path) where T : UnityEngine.Object
        {
            try
            {
                var b = EnsureBundle();
                if (b == null) return null;

                var real = ResolvePath(b, path);
                if (real == null)
                {
                    FFLog.Verbose("ShaderProvider: optional asset '" + path + "' (" + typeof(T).Name + ") is not in the bundle");
                    return null;
                }

                var asset = b.LoadAsset<T>(real);
                FFLog.Verbose("ShaderProvider: optional asset '" + real + "' (" + typeof(T).Name + ") -> " + (asset != null ? "loaded" : "FAILED to load"));
                return asset;
            }
            catch (Exception ex)
            {
                FFLog.Error("ShaderProvider.LoadOptional('" + path + "') failed", ex);
                return null;
            }
        }

        public static Shader Get()
        {
            if (_shader != null) return _shader;
            if (_shaderTried) return null;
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
                FFLog.Error("ShaderProvider.Get failed", ex);
            }
            return _shader;
        }

        public static void Unload()
        {
            FFLog.Verbose("ShaderProvider: unloading bundle");
            if (_bundle != null) _bundle.Unload(false);
            _bundle = null;
            _shader = null;
        }
    }
}
