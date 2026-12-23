using System;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Glow;
using UnityEngine;
using UnityEngine.Rendering;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Arrow;

/// <summary>
/// Flat 3D arrow hovering above ground near the local player, pointing at the followed player. Shown only when the
/// followed player is farther than ArrowMinDistance.
/// </summary>
public class ArrowManager : MonoBehaviour
{
    // size in meters
    private const float Length = 2f;
    private const float Width = 2f;
    private const float Height = 0.5f;
    private const float ShaftWidth = 0.7f;

    private const float NetPollInterval = 0.5f;

    private GameObject _go;
    private Material _mat;
    private Mesh _mesh;          // solid arrow (kept so OnDestroy can free it)
    private Mesh _edgeMesh;      // ArrowSeeThrough: only thin beams along the edges of the arrow
    private MeshFilter _filter;
    private bool _failed;

    private Vector3 _smoothed;
    private bool _hasSmoothed;
    private Vector3 _netPos;
    private bool _netValid;
    private float _nextNetPoll;
    private string _warnedFor;
    private int _srcKind;          // 0 none, 1 player
    private string _srcName;
    private bool _targetLoaded;    // true: the target's Player object is loaded here (so the glow can show it)
    private RangeGate _rangeGate;  // same dead-zone logic as the glow (see RangeGate)

    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private void LateUpdate()
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.LateUpdate", RuleLog.StatusSeconds, $"ArrowManager.LateUpdate(" +
            $") - failed={_failed}, shown={(_go != null && _go.activeSelf)}");
        if (_failed)
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.LateUpdate:49", RuleLog.StatusSeconds, $"ArrowManager.Late" +
                $"Update: returns - when _failed: _failed={(_failed)}");
            return;
        }

        try
        {
            Tick();
        }
        catch (Exception ex)
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.catch:55", RuleLog.StatusSeconds, $"ArrowManager: caught " +
                $"{ex.GetType().FullName}: {ex.Message} - the step is skipped this time and tried again later");
            FFLog.ErrorThrottled("Arrow.LateUpdate", "Arrow update failed", ex);
        }
    }

    private void Tick()
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Tick", RuleLog.StatusSeconds, $"ArrowManager.Tick() - " +
            $"active={ModSettings.Active}, smoothed={_hasSmoothed}, source={_srcKind}");
        if (!ModSettings.Active)
        {
            _hasSmoothed = false;
            _rangeGate.Reset();
            Hide(ModSettings.ModActive ? "mod switched off (General > Enable Mod)" : "mod disabled by the server");
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Tick:69", RuleLog.StatusSeconds, $"ArrowManager.Tick: " +
                $"returns - mod inactive (mine={ModSettings.On}, server={ModSettings.ModActive})");
            return;
        }

        Vector3 targetPos;
        bool hasTarget = TryGetTarget(out targetPos);
        if (!hasTarget)
        {
            _hasSmoothed = false;   // stale smoothed position would make the arrow swing when a target comes back
            _rangeGate.Reset();
            Hide("no target position");
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Tick:79", RuleLog.StatusSeconds, $"ArrowManager.Tick: " +
                $"returns - no target position for '{ModSettings.FollowedPlayer.Value}' (arrow " +
                $"on={ModSettings.ArrowEnabled.Value})");
            return;
        }
        if (Player.m_localPlayer == null)
        {
            Hide("no local player");
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Tick:84", RuleLog.StatusSeconds, $"ArrowManager.Tick: " +
                $"returns - no local player, target at {targetPos}");
            return;
        }

        var local = Player.m_localPlayer.transform.position;

        _smoothed = _hasSmoothed
            ? Vector3.Lerp(_smoothed, targetPos, 1f - Mathf.Exp(-6f * Time.deltaTime))
            : targetPos;
        _hasSmoothed = true;

        var delta = _smoothed - local;
        float distance = delta.magnitude;

        // Inside the range the glow takes over, but only if the target is actually loaded. A target known only from the
        // server's map position has no glow, so the arrow must stay visible. The decision uses the real (not the
        // smoothed) distance, like the glow, with a small dead zone around the limit, so neither of them flickers
        // there.
        float range = ModSettings.ArrowRange();
        float realDistance = (targetPos - local).magnitude;
        bool insideRange = _rangeGate.Evaluate(realDistance, range);
        if (insideRange && _targetLoaded)
        {
            if (_go != null && _go.activeSelf)
            {
                Hide($"target within {range:0} m ({realDistance:0} m)");
            }

            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Tick:107", RuleLog.StatusSeconds, $"ArrowManager.Tick: " +
                $"returns - target within {range:0} m ({realDistance:0} m) and loaded: the glow shows it");
            return;
        }

        Vector3 flat = new Vector3(delta.x, 0f, delta.z);   // horizontal direction, used to place the arrow
        if (flat.sqrMagnitude < 1f)
        {
            // target (almost) straight above/below: place the arrow in front of the player
            flat = PlayerForwardFlat();
            if (distance < 1f)
            {
                Hide("target at player position");
                if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Tick:115", RuleLog.StatusSeconds, $"ArrowManager.Tick:" +
                    $" returns - when distance < 1f: distance={(distance)}");
                return;
            }
        }
        else flat.Normalize();

        // full 3D direction, used to rotate the arrow
        Vector3 aim = ModSettings.ArrowFollowVertical.Value && distance > 0.01f ? delta / distance : flat;

        if (!EnsureObject())
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Tick:122", RuleLog.StatusSeconds, $"ArrowManager.Tick: " +
                $"returns - arrow object missing, failed={_failed}");
            return;
        }

        var pos = local + flat * ModSettings.ArrowOffset.Value;
        float baseY = local.y;
        var zs = ZoneSystem.instance;
        if (zs != null)
            baseY = Mathf.Max(baseY, zs.GetGroundHeight(pos), zs.m_waterLevel);
        pos.y = baseY + ModSettings.ArrowHeight.Value;

        // near-vertical aim: Vector3.up would be degenerate as "up", use the horizontal heading instead
        var up = Mathf.Abs(aim.y) > 0.99f ? flat : Vector3.up;
        _go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(aim, up));
        _go.transform.localScale = Vector3.one * Mathf.Clamp(ModSettings.ArrowSize.Value, 0.5f, 1f);
        ApplyShape();
        ApplyColor();
        if (!_go.activeSelf)
            FFLog.Verbose("Arrow: shown, target " + distance.ToString("0") + " m away, dir " + aim);
        _go.SetActive(true);
        if (FFLog.IsVerbose) FFLog.Every("arrow-pos", 5f, "Arrow: pos=" + pos + " " +
            "dist=" + distance.ToString("0") + " m");
    }

    private static Vector3 PlayerForwardFlat()
    {
        var f = Player.m_localPlayer.transform.forward;
        f.y = 0f;
        var playerForwardFlat = f.sqrMagnitude < 0.0001f ? Vector3.forward : f.normalized;
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.PlayerForwardFlat:148", RuleLog.StatusSeconds, $"ArrowManager." +
            $"PlayerForwardFlat: returns {playerForwardFlat}");
        return playerForwardFlat;
    }

    // ---- target ----

    private bool TryGetTarget(out Vector3 pos)
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.TryGetTarget", RuleLog.StatusSeconds, $"ArrowManager.TryGetTar" +
            $"get() - followed='{ModSettings.FollowedPlayer.Value}', arrow on={ModSettings.ArrowEnabled.Value}");
        pos = default;

        if (!ModSettings.ArrowEnabled.Value)
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.TryGetTarget:158", RuleLog.StatusSeconds, $"ArrowManager.T" +
                $"ryGetTarget: returns false - when !ModSettings.ArrowEnabled.Value: " +
                    $"ModSettings.ArrowEnabled.Value={(ModSettings.ArrowEnabled.Value)}");
            return false;
        }
        if (Player.m_localPlayer == null)
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.TryGetTarget:159", RuleLog.StatusSeconds, $"ArrowManager.T" +
                $"ryGetTarget: returns false - when Player.m_localPlayer == null: " +
                    $"Player.m_localPlayer={(Player.m_localPlayer)}");
            return false;
        }

        var name = ModSettings.FollowedPlayer.Value;
        // follow ended: warn again next time
        if (string.IsNullOrEmpty(name))
        {
            _hasSmoothed = false;
            _srcKind = 0;
            _warnedFor = null;
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.TryGetTarget:162", RuleLog.StatusSeconds, $"ArrowManager.T" +
                $"ryGetTarget: returns false - when string.IsNullOrEmpty(name): name={(name)}");
            return false;
        }

        // exact position if the player is loaded locally
        foreach (var p in Player.GetAllPlayers())
        {
            if (p == null || p == Player.m_localPlayer) continue;
            if (p.GetPlayerName() == name)
            {
                pos = p.transform.position;
                SetSource(1, name);
                _targetLoaded = true;
                if (FFLog.IsVerbose) FFLog.Every("arrow-src", 10f, "Arrow: target '" + name + "' position from " +
                    "loaded player object");
                if (RuleLog.IsOn()) ModLog.Every("ArrowManager.TryGetTarget:174", RuleLog.StatusSeconds, $"ArrowManag" +
                    $"er.TryGetTarget: returns true - '{name}' loaded at {pos}");
                return true;
            }
        }

        // far away: server-shared position (needs "public position" ON for that player)
        if (Time.time >= _nextNetPoll)
        {
            _nextNetPoll = Time.time + NetPollInterval;
            _netValid = false;
            var znet = ZNet.instance;
            if (znet != null)
            {
                foreach (var info in znet.GetPlayerList())
                {
                    if (info.m_name != name) continue;
                    if (info.m_publicPosition)
                    {
                        _netPos = info.m_position;
                        _netValid = true;
                        FFLog.Every("arrow-src", 10f, "Arrow: target '" + name + "' position from server (public " +
                            "position), " + _netPos);
                    }
                    break;
                }
            }

            if (_netValid) _warnedFor = null;
            // position available: if it is lost again, that is worth a new warning
            else if (_warnedFor != name)
            {
                _warnedFor = name;
                FFLog.Warn("No position for '" + name + "'. Player must enable public position (map).");
            }
        }

        if (_netValid)
        {
            pos = _netPos;
            SetSource(1, name);
            _targetLoaded = false;
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.TryGetTarget:207", RuleLog.StatusSeconds, $"ArrowManager.T" +
                $"ryGetTarget: returns true - when _netValid: _netValid={(_netValid)}");
            return true;
        }
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.TryGetTarget:208", RuleLog.StatusSeconds, $"ArrowManager.TryGe" +
            $"tTarget: returns false - no position for '{name}' (server position valid={_netValid})");
        return false;
    }

    /// <summary>Forget the smoothed position when the target source changes (other player).</summary>
    private void SetSource(int kind, string name)
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.SetSource", RuleLog.StatusSeconds, $"ArrowManager.SetSource(ki" +
            $"nd={kind}, name={name})");
        if (kind != _srcKind || !string.Equals(name, _srcName))
        {
            _srcKind = kind;
            _srcName = name;
            _hasSmoothed = false;
            _rangeGate.Reset();
        }
    }

    // ---- object ----

    /// <summary>
    /// The scene object dies on every scene unload (leaving the world). Material and meshes are not scene objects: they
    /// are created once and reused by every new arrow object, so nothing is orphaned.
    /// </summary>
    private bool EnsureObject()
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.EnsureObject", RuleLog.StatusSeconds, $"ArrowManager.EnsureObj" +
            $"ect() - exists={(_go != null)}, failed={_failed}");
        if (_go != null)
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.EnsureObject:233", RuleLog.StatusSeconds, $"ArrowManager.E" +
                $"nsureObject: returns true - when _go != null: _go={(_go)}");
            return true;
        }
        if (!EnsureAssets())
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.EnsureObject:234", RuleLog.StatusSeconds, $"ArrowManager.E" +
                $"nsureObject: returns false - assets missing, failed={_failed}");
            return false;
        }

        _go = new GameObject(Plugin.ObjPrefix + "Arrow");
        _filter = _go.AddComponent<MeshFilter>();
        _filter.sharedMesh = _mesh;
        var r = _go.AddComponent<MeshRenderer>();
        r.sharedMaterial = _mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        _go.SetActive(false);
        FFLog.Verbose("Arrow: object created");
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.EnsureObject:248", RuleLog.StatusSeconds, $"ArrowManager.Ensur" +
            $"eObject: returns true - '{_go.name}' made");
        return true;
    }

    private bool EnsureAssets()
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.EnsureAssets", RuleLog.StatusSeconds, $"ArrowManager.EnsureAss" +
            $"ets() - mat={(_mat != null)}, mesh={(_mesh != null)}, edges={(_edgeMesh != null)}");
        if (_mat != null && _mesh != null && _edgeMesh != null)
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.EnsureAssets:254", RuleLog.StatusSeconds, $"ArrowManager.E" +
                $"nsureAssets: returns true - when _mat != null && _mesh != null && _edgeMesh != null: " +
                    $"_mat={(_mat)}, _mesh={(_mesh)}, _edgeMesh={(_edgeMesh)}");
            return true;
        }

        FreeAssets();   // a half-built or destroyed set must not be left behind when it is created again

        var shader = ShaderProvider.Get();
        if (shader == null)
        {
            _failed = true;
            FFLog.Error("Arrow: outline shader unavailable, arrow disabled until restart");
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.EnsureAssets:263", RuleLog.StatusSeconds, $"ArrowManager.E" +
                $"nsureAssets: returns false - outline shader missing, failed={_failed}");
            return false;
        }

        _mat = new Material(shader) { name = Plugin.ObjPrefix + "ArrowMat", renderQueue = 3102 };
        _mat.SetFloat("_Cull", (float)CullMode.Off);
        _mat.SetFloat("_ZTest", (float)CompareFunction.Always);   // always visible
        _mat.SetFloat("_StencilComp", (float)CompareFunction.Always);
        _mat.SetFloat("_StencilOp", (float)StencilOp.Keep);
        _mat.SetFloat("_ColorMask", 15f);
        _mat.SetFloat("_Width", 0f);

        _mesh = BuildMesh();
        _edgeMesh = BuildEdgeMesh();
        FFLog.Verbose("Arrow: material + meshes created from shader '" + shader.name + "'");
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.EnsureAssets:277", RuleLog.StatusSeconds, $"ArrowManager.Ensur" +
            $"eAssets: returns true - shader '{shader.name}', {_mesh.vertexCount} + {_edgeMesh.vertexCount} vertices");
        return true;
    }

    private void FreeAssets()
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.FreeAssets", RuleLog.StatusSeconds, $"ArrowManager.FreeAssets(" +
            $") - mat={(_mat != null)}, mesh={(_mesh != null)}, edges={(_edgeMesh != null)}");
        if (_mat != null) Destroy(_mat);
        if (_mesh != null) Destroy(_mesh);
        if (_edgeMesh != null) Destroy(_edgeMesh);
        _mat = null; _mesh = null; _edgeMesh = null;
    }

    /// <summary>ArrowSeeThrough: swap between the solid mesh and the edges-only mesh (same material, same
    /// color).</summary>
    private void ApplyShape()
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.ApplyShape", RuleLog.StatusSeconds, $"ArrowManager.ApplyShape(" +
            $") - see-through={ModSettings.ArrowSeeThrough.Value}");
        var want = ModSettings.ArrowSeeThrough.Value ? _edgeMesh : _mesh;
        if (_filter.sharedMesh != want) _filter.sharedMesh = want;
    }

    private void ApplyColor()
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.ApplyColor", RuleLog.StatusSeconds, $"ArrowManager.ApplyColor(" +
            $") - glow colour={ModSettings.ArrowFollowGlowColor.Value}, " +
                $"intensity {ModSettings.GetGlowIntensity():0.00}");
        var c = ModSettings.ArrowFollowGlowColor.Value ? ModSettings.GlowColor.Value : ModSettings.ArrowColor.Value;
        var i = ModSettings.GetGlowIntensity();
        _mat.SetColor(ColorId, new Color(c.r * i, c.g * i, c.b * i, 1f));
    }

    private void Hide(string reason)
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Hide", RuleLog.StatusSeconds, $"ArrowManager.Hide(reason" +
            $"={reason})");
        if (_go != null && _go.activeSelf)
        {
            _go.SetActive(false);
            FFLog.Verbose("Arrow: hidden (" + reason + ")");
        }
    }

    // ---- mesh: arrow along +Z, centered, Length x Width x Height ----

    /// <summary>Arrow outline in XZ (tip first), shared by the solid and the edges-only mesh.</summary>
    private static Vector2[] Outline()
    {
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Outline", RuleLog.StatusSeconds, $"ArrowManager.Outline() - " +
            $"{Length} x {Width} m, shaft {ShaftWidth} m");
        float hl = Length * 0.5f, hw = Width * 0.5f, hs = ShaftWidth * 0.5f;
        return new[]
        {
            new Vector2(0f, hl),     // 0 tip
            new Vector2(hw, 0f),     // 1 head right
            new Vector2(hs, 0f),     // 2 shaft right top
            new Vector2(hs, -hl),    // 3 shaft right end
            new Vector2(-hs, -hl),   // 4 shaft left end
            new Vector2(-hs, 0f),    // 5 shaft left top
            new Vector2(-hw, 0f),    // 6 head left
        };
    }

    private static Mesh BuildMesh()
    {
        float hh = Height * 0.5f;
        var o = Outline();

        var v = new System.Collections.Generic.List<Vector3>();
        var t = new System.Collections.Generic.List<int>();

        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Tri", RuleLog.StatusSeconds, $"ArrowManager.Tri(a={a}, " +
                $"b={b}, c={c})");
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }
        Vector3 P(int idx, float y)
        {
            var buildMesh = new Vector3(o[idx].x, y, o[idx].y);
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.BuildMesh:350", RuleLog.StatusSeconds, $"ArrowManager.Buil" +
                $"dMesh: returns {buildMesh}");
            return buildMesh;
        }

        foreach (float y in new[] { hh, -hh })
        {
            Tri(P(0, y), P(1, y), P(6, y));   // head
            Tri(P(5, y), P(2, y), P(3, y));   // shaft
            Tri(P(5, y), P(3, y), P(4, y));
        }

        for (int i = 0; i < o.Length; i++)    // sides
        {
            int j = (i + 1) % o.Length;
            Tri(P(i, hh), P(j, hh), P(j, -hh));
            Tri(P(i, hh), P(j, -hh), P(i, -hh));
        }

        var m = new Mesh { name = Plugin.ObjPrefix + "ArrowMesh" };
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        var buildMeshResult = m;
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.BuildMesh:371", RuleLog.StatusSeconds, $"ArrowManager.BuildMes" +
            $"h: returns {buildMeshResult}");
        return buildMeshResult;
    }

    // ---- see-through arrow: the 21 edges of the arrow (top ring, bottom ring, verticals) as thin square beams ----

    /// <summary>Total thickness of an edge beam in metres (before the Size setting scales the whole arrow). Make it
    /// smaller for thinner borders.</summary>
    private const float EdgeThickness = 0.03f;

    private static Mesh BuildEdgeMesh()
    {
        float hh = Height * 0.5f;
        var o = Outline();

        var v = new System.Collections.Generic.List<Vector3>();
        var t = new System.Collections.Generic.List<int>();

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Quad", RuleLog.StatusSeconds, $"ArrowManager.Quad(a={a}, " +
                $"b={b}, c={c}, d={d})");
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        // one closed square beam from a to b (extended by half a thickness so the corners overlap without gaps)
        void Beam(Vector3 a, Vector3 b)
        {
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.Beam", RuleLog.StatusSeconds, $"ArrowManager.Beam(a={a}, " +
                $"b={b})");
            float h = EdgeThickness * 0.5f;
            var dir = (b - a).normalized;
            a -= dir * h; b += dir * h;

            var refAxis = Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up;
            var s1 = Vector3.Cross(dir, refAxis).normalized * h;
            var s2 = Vector3.Cross(dir, s1).normalized * h;

            Vector3 a0 = a + s1 + s2, a1 = a - s1 + s2, a2 = a - s1 - s2, a3 = a + s1 - s2;
            Vector3 b0 = b + s1 + s2, b1 = b - s1 + s2, b2 = b - s1 - s2, b3 = b + s1 - s2;

            Quad(a0, a1, b1, b0);   // 4 long faces
            Quad(a1, a2, b2, b1);
            Quad(a2, a3, b3, b2);
            Quad(a3, a0, b0, b3);
            Quad(a0, a3, a2, a1);   // 2 end caps
            Quad(b0, b1, b2, b3);
        }

        Vector3 P(int idx, float y)
        {
            var buildEdgeMesh = new Vector3(o[idx].x, y, o[idx].y);
            if (RuleLog.IsOn()) ModLog.Every("ArrowManager.BuildEdgeMesh:420", RuleLog.StatusSeconds, $"ArrowManager." +
                $"BuildEdgeMesh: returns {buildEdgeMesh}");
            return buildEdgeMesh;
        }

        for (int i = 0; i < o.Length; i++)
        {
            int j = (i + 1) % o.Length;
            Beam(P(i, hh), P(j, hh));      // top outline
            Beam(P(i, -hh), P(j, -hh));    // bottom outline
            Beam(P(i, hh), P(i, -hh));     // vertical edge
        }

        var m = new Mesh { name = Plugin.ObjPrefix + "ArrowEdgeMesh" };
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        var buildEdgeMeshResult = m;
        if (RuleLog.IsOn()) ModLog.Every("ArrowManager.BuildEdgeMesh:435", RuleLog.StatusSeconds, $"ArrowManager.Buil" +
            $"dEdgeMesh: returns {buildEdgeMeshResult}");
        return buildEdgeMeshResult;
    }

    private void OnDestroy()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ArrowManager.OnDestroy() - object={(_go != null)}");
        FFLog.Verbose("Arrow: OnDestroy");
        if (_go != null) Destroy(_go);
        FreeAssets();
    }
}
