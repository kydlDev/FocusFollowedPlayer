// ShaderProvider.cs - The shader of the arrow from the mod's asset bundle (embedded in the DLL). Loaded ...

using System.IO;
using System.Linq;
using KydlCore.Common;
using UnityEngine;

namespace FocusFollowedPlayer.Glow;

/// <summary>
///     The shader of the arrow from the mod's asset bundle (embedded in the DLL). Loaded once, on the first call.
/// </summary>
public static class ShaderProvider
{
    private const string BundleName = "focusfollowedplayer";
    private const string ShaderFile = "focusfollowedplayeroutline.shader";

    private static AssetBundle _bundle;
    private static Shader _shader;
    private static bool _tried;

    /// <summary>Expected outcome: the shader, or null when the bundle has none (written to the log once).</summary>
    public static Shader Get()
    {
        if (_shader == null && !_tried)
        {
            _tried = true;
            _bundle = KyBundles.Load(BundleName);
            _shader = _bundle != null ? Find(_bundle) : null;
            if (_shader == null)
            {
                ModLog.Error($"ShaderProvider: no shader (bundle loaded: {_bundle != null}) - the arrow is off");
            }
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ShaderProvider.Get", RuleLog.StatusSeconds, $"ShaderProvider.Get: returns {_shader}");
        }

        return _shader;
    }

    /// <summary>The mod is unloaded: the bundle goes, what was made from it stays until its owner removes it.</summary>
    public static void Unload()
    {
        ModLog.Verbose($"ShaderProvider.Unload: bundle={_bundle != null}");
        if (_bundle != null)
        {
            _bundle.Unload(false);
        }

        _bundle = null;
        _shader = null;
        _tried = false;
    }

    private static Shader Find(AssetBundle bundle)
    {
        string path = bundle.GetAllAssetNames().FirstOrDefault(name => Path.GetFileName(name) == ShaderFile);
        Shader found = path != null ? bundle.LoadAsset<Shader>(path) : null;
        ModLog.Verbose($"ShaderProvider.Find: returns {found}, path {path}");
        return found;
    }
}
