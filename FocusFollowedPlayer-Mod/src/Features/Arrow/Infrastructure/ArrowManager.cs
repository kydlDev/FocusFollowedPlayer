// ArrowManager.cs - Flat 3D arrow hovering above ground near the local player, pointing at the followed ...

using System;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Core;
using FocusFollowedPlayer.Glow;
using KydlCore.Common;
using UnityEngine;
using UnityEngine.Rendering;

namespace FocusFollowedPlayer.Arrow;

/// <summary>
///     Flat 3D arrow hovering above ground near the local player, pointing at the followed player. Shown only when the
///     followed player is farther than ArrowMinDistance.
/// </summary>
public class ArrowManager : MonoBehaviour
{
    private const float SmoothPerSecond = 6f;
    private const float NearMetres = 1f;
    private const float NearlyUpright = 0.99f;
    private const float TinySquare = 0.0001f;
    private const float SmallestSize = 0.5f;
    private const float AllColorChannels = 15f;
    private const int DrawAfterGlow = 3102;

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private readonly FollowedPosition _followed = new();
    private readonly RangeGate _rangeGate = new(); // same dead zone as the glow

    private Mesh _edges; // ArrowSeeThrough
    private bool _failed;
    private MeshFilter _filter;
    private GameObject _go;
    private Material _material;
    private string _smoothedFor;
    private Vector3 _smoothed;
    private Mesh _solid;

    private void LateUpdate()
    {
        try
        {
            string why = _failed ? "no shader" : Tick();
            if (why != null && _go != null && _go.activeSelf)
            {
                _go.SetActive(false);
                ModLog.Verbose($"ArrowManager.LateUpdate: hidden - {why}"); // not every frame
            }

            if (RuleLog.IsOn())
            {
                ModLog.Every("ArrowManager.LateUpdate", RuleLog.StatusSeconds,
                    $"ArrowManager.LateUpdate: {why ?? "shown"}, following '{ModSettings.FollowedPlayer.Value}'");
            }
        }
        catch (Exception ex)
        {
            if (RareErrors.IsDue("ArrowManager.LateUpdate"))
            {
                ModLog.Error($"ArrowManager.LateUpdate: caught {ex.GetType().FullName}: {ex.Message}, " +
                             $"skipped this time {ex.StackTrace}");
            }
        }
    }

    private void OnDestroy()
    {
        ModLog.Verbose($"ArrowManager.OnDestroy: object={_go != null}, material={_material != null}");
        if (_go != null)
        {
            Destroy(_go);
        }

        FreeAssets();
    }

    /// Expected outcome: null when the arrow is shown, else the reason why not.
    private string Tick()
    {
        string name = ModSettings.FollowedPlayer.Value;
        string why;
        bool aimed = false;
        if (!ModSettings.Active)
        {
            why = ModSettings.ModActive ? "mod switched off (General > Enable Mod)" : "mod disabled by the server";
        }
        else if (!ModSettings.ArrowEnabled.Value || string.IsNullOrEmpty(name))
        {
            why = "arrow off or nobody followed";
            _followed.Forget();
        }
        else if (Player.m_localPlayer == null)
        {
            why = "no local player";
        }
        else if (!_followed.TryGet(name, out Vector3 target))
        {
            why = "no target position";
        }
        else
        {
            aimed = true;
            why = Aim(name, target);
        }

        // an old smoothed position would make the arrow swing when a target comes back
        if (!aimed)
        {
            _smoothedFor = null;
            _rangeGate.Reset();
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ArrowManager.Tick", RuleLog.StatusSeconds, $"ArrowManager.Tick: returns {why ?? "shown"}");
        }

        return why;
    }

    /// Smooths the target and places the arrow. Expected outcome: null when it is shown, else the reason.
    private string Aim(string name, Vector3 target)
    {
        Vector3 local = Player.m_localPlayer.transform.position;
        if (_smoothedFor != name)
        {
            _smoothedFor = name;
            _smoothed = target;
            _rangeGate.Reset();
        }

        _smoothed = Vector3.Lerp(_smoothed, target, 1f - Mathf.Exp(-SmoothPerSecond * Time.deltaTime));

        // Inside the range the glow takes over, but only for a loaded player: one known only from the map has no glow.
        // The real (not the smoothed) distance decides, as for the glow, so neither of them flickers at the limit.
        bool inside = _rangeGate.Evaluate(Vector3.Distance(target, local), ModSettings.ArrowRange());
        string why = null;
        if (inside && _followed.Loaded)
        {
            why = "near enough for the glow";
        }
        else if ((_smoothed - local).magnitude < NearMetres)
        {
            why = "target at player position";
        }
        else if (!EnsureObject())
        {
            why = "no shader";
        }
        else
        {
            Place(local, _smoothed - local);
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ArrowManager.Aim", RuleLog.StatusSeconds,
                $"ArrowManager.Aim: returns {why ?? "shown"}, target {target}, inside={inside}");
        }

        return why;
    }

    private void Place(Vector3 local, Vector3 toTarget)
    {
        var flat = new Vector3(toTarget.x, 0f, toTarget.z);
        // almost straight above or below: the arrow stands in front of the player
        flat = flat.sqrMagnitude < NearMetres ? PlayerForwardFlat() : flat.normalized;
        Vector3 aim = ModSettings.ArrowFollowVertical.Value ? toTarget.normalized : flat;

        Vector3 position = local + flat * ModSettings.ArrowOffset.Value;
        float ground = local.y;
        ZoneSystem zones = ZoneSystem.instance;
        if (zones != null)
        {
            ground = Mathf.Max(ground, zones.GetGroundHeight(position), zones.m_waterLevel);
        }

        position.y = ground + ModSettings.ArrowHeight.Value;
        // an upright aim has no use for "up": the horizontal direction takes its place
        Vector3 up = Mathf.Abs(aim.y) > NearlyUpright ? flat : Vector3.up;
        _go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim, up));
        _go.transform.localScale = Vector3.one * Mathf.Clamp(ModSettings.ArrowSize.Value, SmallestSize, 1f);
        ApplyLook();
        _go.SetActive(true);
        if (RuleLog.IsOn())
        {
            ModLog.Every("ArrowManager.Place", RuleLog.StatusSeconds,
                $"ArrowManager.Place: at {position}, aim {aim}, {toTarget.magnitude:0} m");
        }
    }

    private static Vector3 PlayerForwardFlat()
    {
        Vector3 forward = Player.m_localPlayer.transform.forward;
        forward.y = 0f;
        Vector3 flat = forward.sqrMagnitude < TinySquare ? Vector3.forward : forward.normalized;
        if (RuleLog.IsOn())
        {
            ModLog.Every("ArrowManager.PlayerForwardFlat", RuleLog.StatusSeconds,
                $"ArrowManager.PlayerForwardFlat: returns {flat}");
        }

        return flat;
    }

    /// Solid or only the edges, and the colour of the glow or its own.
    private void ApplyLook()
    {
        Mesh shape = ModSettings.ArrowSeeThrough.Value ? _edges : _solid;
        if (_filter.sharedMesh != shape)
        {
            _filter.sharedMesh = shape;
        }

        Color color = ModSettings.ArrowFollowGlowColor.Value
            ? ModSettings.GlowColor.Value
            : ModSettings.ArrowColor.Value;
        float glow = ModSettings.GetGlowIntensity();
        _material.SetColor(ColorId, new Color(color.r * glow, color.g * glow, color.b * glow, 1f));
        if (RuleLog.IsOn())
        {
            ModLog.Every("ArrowManager.ApplyLook", RuleLog.StatusSeconds,
                $"ArrowManager.ApplyLook: {shape.name}, colour {color}, strength {glow}");
        }
    }

    /// The object dies with every scene (leaving the world); material and meshes are made once and used again.
    private bool EnsureObject()
    {
        bool ready = _go != null;
        if (!ready && EnsureAssets())
        {
            _go = new GameObject(Plugin.ObjPrefix + "Arrow");
            _filter = _go.AddComponent<MeshFilter>();
            _filter.sharedMesh = _solid;
            var view = _go.AddComponent<MeshRenderer>();
            view.sharedMaterial = _material;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.receiveShadows = false;
            view.lightProbeUsage = LightProbeUsage.Off;
            view.reflectionProbeUsage = ReflectionProbeUsage.Off;
            view.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            _go.SetActive(false);
            ready = true;
        }

        if (RuleLog.IsOn())
        {
            ModLog.Every("ArrowManager.EnsureObject", RuleLog.StatusSeconds,
                $"ArrowManager.EnsureObject: returns {ready}");
        }

        return ready;
    }

    private bool EnsureAssets()
    {
        bool ready = _material != null && _solid != null && _edges != null;
        if (!ready)
        {
            FreeAssets(); // nothing of a half-built or destroyed set stays behind
            Shader shader = ShaderProvider.Get();
            _failed = shader == null; // told by ShaderProvider; the arrow stays off until the next start
            ready = !_failed;
            if (ready)
            {
                _material = new Material(shader)
                {
                    name = Plugin.ObjPrefix + "ArrowMat",
                    renderQueue = DrawAfterGlow
                };
                _material.SetFloat("_Cull", (float)CullMode.Off);
                _material.SetFloat("_ZTest", (float)CompareFunction.Always); // seen through everything
                _material.SetFloat("_StencilComp", (float)CompareFunction.Always);
                _material.SetFloat("_StencilOp", (float)StencilOp.Keep);
                _material.SetFloat("_ColorMask", AllColorChannels);
                _material.SetFloat("_Width", 0f);
                _solid = ArrowMesh.Solid();
                _edges = ArrowMesh.Edges();
            }
        }

        ModLog.Verbose($"ArrowManager.EnsureAssets: returns {ready}");
        return ready;
    }

    private void FreeAssets()
    {
        ModLog.Verbose($"ArrowManager.FreeAssets: material={_material != null}, meshes={_solid != null}");
        foreach (UnityEngine.Object asset in new UnityEngine.Object[] { _material, _solid, _edges })
        {
            if (asset != null)
            {
                Destroy(asset);
            }
        }

        _material = null;
        _solid = null;
        _edges = null;
    }
}
