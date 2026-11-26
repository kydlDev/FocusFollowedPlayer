using System;
using System.Collections.Generic;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using UnityEngine;
using UnityEngine.Rendering;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Glow;

/// <summary>
/// Thin glowing outline around the followed player.
/// Per source renderer: a "clear" clone (wipes our stencil bit), a "mask" clone (writes it) and a
/// "hull" clone (extruded outline, drawn only where the bit is not set).
/// </summary>
public class GlowManager : MonoBehaviour
{
    private const float RescanInterval = 0.5f;
    private const float FindInterval = 0.25f;

    private class Entry
    {
        public Renderer Source;
        public Renderer Clear;
        public Renderer Mask;
        public Renderer Hull;
        public Transform[] Bones;   // last bone array copied to the clones (SkinnedMeshRenderer.bones returns a new array each call)
    }

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int WidthId = Shader.PropertyToID("_Width");
    private static readonly int ZTestId = Shader.PropertyToID("_ZTest");
    private static readonly int CullId = Shader.PropertyToID("_Cull");
    private static readonly int StencilCompId = Shader.PropertyToID("_StencilComp");
    private static readonly int StencilOpId = Shader.PropertyToID("_StencilOp");
    private static readonly int ColorMaskId = Shader.PropertyToID("_ColorMask");

    private Material _clearMat;
    private Material _maskMat;
    private Material _hullMat;
    private bool _loadFailed;

    private Component _target;   // the followed Player
    private readonly List<Entry> _entries = new();
    private float _nextRescan;
    private float _nextFind;
    private float _nextVisCheck;
    private float _nextDiag;
    private bool _diagArmed;
    private int _culledStreak;
    private bool _wasInRange = true;
    private RangeGate _rangeGate;   // same dead-zone logic as the arrow (see RangeGate)

    private void Update()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.Update", 2d)) ModLog.Every("Entry.Update", 2d, $"Entry.Update() - load failed={_loadFailed}, target={(_target != null ? _target.name : "<none>")}, outlines={_entries.Count}");
        if (_loadFailed) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Update:58", 2d)) ModLog.Every("Entry.Update:58", 2d, $"Entry.Update: returns (line 58) - when _loadFailed: _loadFailed={(_loadFailed)}"); return; }

        try
        {
            var wanted = ModSettings.Active && ModSettings.GlowEnabled.Value ? FindTarget() : null;

            if (wanted != _target)
            {
                FFLog.Verbose("Glow: target changed '" + NameOf(_target) + "' -> '" + NameOf(wanted) + "'");
                ClearOutlines();
                _target = wanted;
                _wasInRange = true;
                _rangeGate.Reset();
            }

            if (_target == null) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Update:73", 2d)) ModLog.Every("Entry.Update:73", 2d, $"Entry.Update: returns (line 73) - when _target == null: _target={(_target)}"); return; }

            // beyond the glow range the glow is off (the arrow takes over)
            if (!InGlowRange(_target))
            {
                if (_wasInRange) SetClonesEnabled(false);
                _wasInRange = false;
                { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Update:80", 2d)) ModLog.Every("Entry.Update:80", 2d, $"Entry.Update: returns (line 80) - target out of glow range ({ModSettings.GlowRange():0} m), outlines hidden"); return; }
            }
            _wasInRange = true;

            if (!EnsureMaterials()) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Update:84", 2d)) ModLog.Every("Entry.Update:84", 2d, $"Entry.Update: returns (line 84) - materials missing, load failed={_loadFailed}"); return; }

            UpdateMaterials();

            if (Time.time >= _nextRescan)
            {
                _nextRescan = Time.time + RescanInterval;
                Rescan();
            }

            SyncEnabled();
            CheckVisibility();
        }
        catch (Exception ex)
        {
            if (ModLog.IsDue("GlowManager.catch:97", 5d)) ModLog.Every("GlowManager.catch:97", 5d, $"GlowManager: caught {ex.GetType().FullName}: {ex.Message} (line 97) - the step is skipped this time and tried again later");
            FFLog.ErrorThrottled("Glow.Update", "Glow update failed", ex);
        }
    }

    private bool InGlowRange(Component target)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.InGlowRange", 2d)) ModLog.Every("Entry.InGlowRange", 2d, $"Entry.InGlowRange(target={target})");
        var local = Player.m_localPlayer;
        if (local == null || target == null) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.InGlowRange:107", 2d)) ModLog.Every("Entry.InGlowRange:107", 2d, $"Entry.InGlowRange: returns false (line 107) - inputs (target={target})"); return false; }
        // AllowGlowAtAnyDistance overrides the glow distance (and the sync setting). The arrow keeps its own range.
        if (ModSettings.AllowGlowAtAnyDistance.Value)
        {
            _rangeGate.Reset();
            { if (RuleLog.IsOn() && ModLog.IsDue("Entry.InGlowRange:112", 2d)) ModLog.Every("Entry.InGlowRange:112", 2d, $"Entry.InGlowRange: returns true (line 112) - inputs (target={target})"); return true; }
        }
        // real distance + dead zone around the limit: the arrow decides the same way, so near the limit
        // neither of them flickers on/off
        float distance = Vector3.Distance(local.transform.position, target.transform.position);
        { var returnedAt117 = _rangeGate.Evaluate(distance, ModSettings.GlowRange()); if (RuleLog.IsOn() && ModLog.IsDue("Entry.InGlowRange:117", 2d)) ModLog.Every("Entry.InGlowRange:117", 2d, $"Entry.InGlowRange: returns {returnedAt117} (line 117)"); return returnedAt117; }
    }

    private void SetClonesEnabled(bool on)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.SetClonesEnabled", 2d)) ModLog.Every("Entry.SetClonesEnabled", 2d, $"Entry.SetClonesEnabled(on={on})");
        for (int i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];
            if (e.Clear != null) e.Clear.enabled = on;
            if (e.Mask != null) e.Mask.enabled = on;
            if (e.Hull != null) e.Hull.enabled = on;
        }
    }

    private static string NameOf(Component c)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.NameOf", 2d)) ModLog.Every("Entry.NameOf", 2d, $"Entry.NameOf(c={c})");
        if (c == null) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.NameOf:135", 2d)) ModLog.Every("Entry.NameOf:135", 2d, $"Entry.NameOf: returns \"<none>\" (line 135) - inputs (c={c})"); return "<none>"; }
        var p = c as Player;
        { var returnedAt137 = p != null ? p.GetPlayerName() : c.name; if (RuleLog.IsOn() && ModLog.IsDue("Entry.NameOf:137", 2d)) ModLog.Every("Entry.NameOf:137", 2d, $"Entry.NameOf: returns {returnedAt137} (line 137)"); return returnedAt137; }
    }

    // ---- target ----

    private Component FindTarget()
    {
        var name = ModSettings.FollowedPlayer.Value;
        if (string.IsNullOrEmpty(name)) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.FindTarget:146", 2d)) ModLog.Every("Entry.FindTarget:146", 2d, $"Entry.FindTarget: returns null (line 146) - when string.IsNullOrEmpty(name): name={(name)}"); return null; }

        // cached target only while it is still the followed player (else the old glow lingers after switching/stopping)
        var cached = _target as Player;
        if (cached != null && Time.time < _nextFind && cached.GetPlayerName() == name) { var returnedAt150 = cached; if (RuleLog.IsOn() && ModLog.IsDue("Entry.FindTarget:150", 2d)) ModLog.Every("Entry.FindTarget:150", 2d, $"Entry.FindTarget: returns {returnedAt150} (line 150) - when cached != null && Time.time < _nextFind && cached.GetPlayerName() == name: cached={cached}, Time.time={Time.time}, _nextFind={_nextFind}, name={name}"); return returnedAt150; }
        _nextFind = Time.time + FindInterval;

        foreach (var p in Player.GetAllPlayers())
        {
            if (p == null || p == Player.m_localPlayer) continue;
            if (p.GetPlayerName() == name) { var returnedAt156 = p; if (RuleLog.IsOn() && ModLog.IsDue("Entry.FindTarget:156", 2d)) ModLog.Every("Entry.FindTarget:156", 2d, $"Entry.FindTarget: returns {returnedAt156} (line 156) - when p.GetPlayerName() == name: name={name}"); return returnedAt156; }
        }

        if (FFLog.IsVerbose) FFLog.Every("glow-notloaded", 15f, "Glow: followed player '" + name + "' is not loaded nearby, no glow");
        { if (RuleLog.IsOn() && ModLog.IsDue("Entry.FindTarget:160", 2d)) ModLog.Every("Entry.FindTarget:160", 2d, $"Entry.FindTarget: returns null (line 160) - '{name}' not loaded nearby ({Player.GetAllPlayers().Count} player(s) loaded)"); return null; }
    }

    // ---- materials / bundle ----

    private bool EnsureMaterials()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.EnsureMaterials", 2d)) ModLog.Every("Entry.EnsureMaterials", 2d, $"Entry.EnsureMaterials() - hull={(_hullMat != null)}, mask={(_maskMat != null)}, clear={(_clearMat != null)}");
        if (_hullMat != null && _maskMat != null && _clearMat != null) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.EnsureMaterials:168", 2d)) ModLog.Every("Entry.EnsureMaterials:168", 2d, $"Entry.EnsureMaterials: returns true (line 168) - when _hullMat != null && _maskMat != null && _clearMat != null: _hullMat={(_hullMat)}, _maskMat={(_maskMat)}, _clearMat={(_clearMat)}"); return true; }

        var shader = ShaderProvider.Get();
        if (shader == null)
        {
            _loadFailed = true;
            FFLog.Error("Glow: outline shader unavailable, glow disabled until restart");
            { if (RuleLog.IsOn() && ModLog.IsDue("Entry.EnsureMaterials:175", 2d)) ModLog.Every("Entry.EnsureMaterials:175", 2d, $"Entry.EnsureMaterials: returns false (line 175) - outline shader missing, load failed={_loadFailed}"); return false; }
        }

        // clear: wipes our stencil bit (whatever the game left in it) around the player, no color.
        // Without this the hull is rejected everywhere when something else already set the bit -> no glow at all.
        _clearMat = new Material(shader) { name = Plugin.ObjPrefix + "ClearMat", renderQueue = 3099 };
        _clearMat.SetFloat(CullId, (float)CullMode.Off);
        _clearMat.SetFloat(StencilCompId, (float)CompareFunction.Always);
        _clearMat.SetFloat(StencilOpId, (float)StencilOp.Zero);
        _clearMat.SetFloat(ColorMaskId, 0f);

        _maskMat = new Material(shader) { name = Plugin.ObjPrefix + "MaskMat", renderQueue = 3100 };
        _maskMat.SetFloat(CullId, (float)CullMode.Back);
        _maskMat.SetFloat(StencilCompId, (float)CompareFunction.Always);
        _maskMat.SetFloat(StencilOpId, (float)StencilOp.Replace);
        _maskMat.SetFloat(ColorMaskId, 0f);
        _maskMat.SetFloat(WidthId, 0f);

        _hullMat = new Material(shader) { name = Plugin.ObjPrefix + "HullMat", renderQueue = 3101 };
        _hullMat.SetFloat(CullId, (float)CullMode.Front);
        _hullMat.SetFloat(StencilCompId, (float)CompareFunction.NotEqual);
        _hullMat.SetFloat(StencilOpId, (float)StencilOp.Keep);
        _hullMat.SetFloat(ColorMaskId, 15f);
        FFLog.Verbose("Glow: clear + mask + hull materials created from shader '" + shader.name + "'");
        { if (RuleLog.IsOn() && ModLog.IsDue("Entry.EnsureMaterials:199", 2d)) ModLog.Every("Entry.EnsureMaterials:199", 2d, $"Entry.EnsureMaterials: returns true (line 199) - 3 materials from shader '{shader.name}'"); return true; }
    }

    private void UpdateMaterials()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.UpdateMaterials", 2d)) ModLog.Every("Entry.UpdateMaterials", 2d, $"Entry.UpdateMaterials() - colour {ModSettings.GlowColor.Value}, intensity {ModSettings.GetGlowIntensity():0.00}");
        var c = ModSettings.GlowColor.Value;
        var i = ModSettings.GetGlowIntensity();
        var w = ModSettings.GlowWidth.Value;
        _hullMat.SetColor(ColorId, new Color(c.r * i, c.g * i, c.b * i, 1f));
        _hullMat.SetFloat(WidthId, w);
        _clearMat.SetFloat(WidthId, w + 2f);   // a bit wider than the hull so the whole ring is wiped

        var z = (float)(ModSettings.GlowThroughWalls.Value ? CompareFunction.Always : CompareFunction.LessEqual);
        _hullMat.SetFloat(ZTestId, z);
        _maskMat.SetFloat(ZTestId, z);
        _clearMat.SetFloat(ZTestId, z);
    }

    // ---- clones ----

    private void Rescan()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.Rescan", 2d)) ModLog.Every("Entry.Rescan", 2d, $"Entry.Rescan() - outlines before={_entries.Count}, target={(_target != null ? _target.name : "<none>")}");
        int removed = 0, added = 0, failed = 0;

        // drop dead entries
        for (int i = _entries.Count - 1; i >= 0; i--)
        {
            var e = _entries[i];
            if (e.Source == null)
            {
                if (e.Clear != null) Destroy(e.Clear.gameObject);
                if (e.Mask != null) Destroy(e.Mask.gameObject);
                if (e.Hull != null) Destroy(e.Hull.gameObject);
                _entries.RemoveAt(i);
                removed++;
            }
            else RefreshBones(e);
        }

        foreach (var r in _target.GetComponentsInChildren<Renderer>(true))
        {
            if (!Eligible(r) || HasEntry(r)) continue;

            var clear = CreateClone(r, _clearMat, Plugin.ObjPrefix + "Clear");
            var mask = CreateClone(r, _maskMat, Plugin.ObjPrefix + "Mask");
            var hull = CreateClone(r, _hullMat, Plugin.ObjPrefix + "Hull");
            if (clear == null || mask == null || hull == null)
            {
                if (clear != null) Destroy(clear.gameObject);
                if (mask != null) Destroy(mask.gameObject);
                if (hull != null) Destroy(hull.gameObject);
                failed++;
                FFLog.Verbose("Glow: could not clone renderer '" + r.name + "' (" + r.GetType().Name + ")");
                continue;
            }
            var srcSkinned = r as SkinnedMeshRenderer;
            _entries.Add(new Entry { Source = r, Clear = clear, Mask = mask, Hull = hull, Bones = srcSkinned != null ? srcSkinned.bones : null });
            added++;
            FFLog.Verbose("Glow: outlined renderer '" + r.name + "' (" + r.GetType().Name + ")");
        }

        if (added > 0 || removed > 0 || failed > 0)
            FFLog.Verbose("Glow: rescan of '" + NameOf(_target) + "': +" + added + " -" + removed +
                " failed=" + failed + " total=" + _entries.Count);
    }

    private bool HasEntry(Renderer r)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.HasEntry", 2d)) ModLog.Every("Entry.HasEntry", 2d, $"Entry.HasEntry(r={r})");
        for (int i = 0; i < _entries.Count; i++)
            if (_entries[i].Source == r) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.HasEntry:271", 2d)) ModLog.Every("Entry.HasEntry:271", 2d, $"Entry.HasEntry: returns true (line 271) - inputs (r={r})"); return true; }
        { if (RuleLog.IsOn() && ModLog.IsDue("Entry.HasEntry:272", 2d)) ModLog.Every("Entry.HasEntry:272", 2d, $"Entry.HasEntry: returns false (line 272) - inputs (r={r})"); return false; }
    }

    private static bool Eligible(Renderer r)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.Eligible", 2d)) ModLog.Every("Entry.Eligible", 2d, $"Entry.Eligible(r={r})");
        if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer)) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Eligible:278", 2d)) ModLog.Every("Entry.Eligible:278", 2d, $"Entry.Eligible: returns false (line 278) - inputs (r={r})"); return false; }
        if (r.name.StartsWith(Plugin.ObjPrefix, StringComparison.Ordinal)) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Eligible:279", 2d)) ModLog.Every("Entry.Eligible:279", 2d, $"Entry.Eligible: returns false (line 279) - inputs (r={r})"); return false; }
        if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Eligible:280", 2d)) ModLog.Every("Entry.Eligible:280", 2d, $"Entry.Eligible: returns false (line 280) - inputs (r={r})"); return false; }
        { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Eligible:281", 2d)) ModLog.Every("Entry.Eligible:281", 2d, $"Entry.Eligible: returns true (line 281) - inputs (r={r})"); return true; }
    }

    private static Renderer CreateClone(Renderer src, Material mat, string name)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.CreateClone", 2d)) ModLog.Every("Entry.CreateClone", 2d, $"Entry.CreateClone(src={src}, mat={mat}, name={name})");
        var go = new GameObject(name);
        go.transform.SetParent(src.transform, false);
        go.layer = src.gameObject.layer;

        Renderer clone;
        int subMeshes;

        var smr = src as SkinnedMeshRenderer;
        if (smr != null)
        {
            if (smr.sharedMesh == null) { Destroy(go); { if (RuleLog.IsOn() && ModLog.IsDue("Entry.CreateClone:297", 2d)) ModLog.Every("Entry.CreateClone:297", 2d, $"Entry.CreateClone: returns null (line 297) - inputs (src={src}, mat={mat}, name={name})"); return null; } }
            var c = go.AddComponent<SkinnedMeshRenderer>();
            c.sharedMesh = smr.sharedMesh;
            c.bones = smr.bones;
            c.rootBone = smr.rootBone;
            c.updateWhenOffscreen = smr.updateWhenOffscreen;
            c.localBounds = smr.localBounds;   // after bones/rootBone: assigning those can reset the bounds
            clone = c;
            subMeshes = smr.sharedMesh.subMeshCount;
        }
        else
        {
            var mf = src.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) { Destroy(go); { if (RuleLog.IsOn() && ModLog.IsDue("Entry.CreateClone:310", 2d)) ModLog.Every("Entry.CreateClone:310", 2d, $"Entry.CreateClone: returns null (line 310) - inputs (src={src}, mat={mat}, name={name})"); return null; } }
            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            clone = go.AddComponent<MeshRenderer>();
            subMeshes = mf.sharedMesh.subMeshCount;
        }

        var mats = new Material[subMeshes];
        for (int i = 0; i < subMeshes; i++) mats[i] = mat;
        clone.sharedMaterials = mats;

        clone.shadowCastingMode = ShadowCastingMode.Off;
        clone.receiveShadows = false;
        clone.lightProbeUsage = LightProbeUsage.Off;
        clone.reflectionProbeUsage = ReflectionProbeUsage.Off;
        clone.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        clone.enabled = src.enabled;
        { var returnedAt326 = clone; if (RuleLog.IsOn() && ModLog.IsDue("Entry.CreateClone:326", 2d)) ModLog.Every("Entry.CreateClone:326", 2d, $"Entry.CreateClone: returns {returnedAt326} (line 326)"); return returnedAt326; }
    }

    private static void RefreshBones(Entry e)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.RefreshBones", 2d)) ModLog.Every("Entry.RefreshBones", 2d, $"Entry.RefreshBones(e={e})");
        var s = e.Source as SkinnedMeshRenderer;
        if (s == null) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.RefreshBones:333", 2d)) ModLog.Every("Entry.RefreshBones:333", 2d, $"Entry.RefreshBones: returns (line 333) - inputs (e={e})"); return; }

        // read the source bones once and compare with the cached copy (one array copy per renderer per rescan)
        var sb = s.bones;
        bool bonesChanged = !SameBones(e.Bones, sb);
        if (bonesChanged) e.Bones = sb;

        Apply(e.Clear as SkinnedMeshRenderer, s, sb, bonesChanged);
        Apply(e.Mask as SkinnedMeshRenderer, s, sb, bonesChanged);
        Apply(e.Hull as SkinnedMeshRenderer, s, sb, bonesChanged);
    }

    private static void Apply(SkinnedMeshRenderer c, SkinnedMeshRenderer s, Transform[] sb, bool bonesChanged)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.Apply", 2d)) ModLog.Every("Entry.Apply", 2d, $"Entry.Apply(c={c}, s={s}, sb={sb}, bonesChanged={bonesChanged})");
        if (c == null) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Apply:348", 2d)) ModLog.Every("Entry.Apply:348", 2d, $"Entry.Apply: returns (line 348) - inputs (c={c}, s={s}, sb={sb}, bonesChanged={bonesChanged})"); return; }

        // a new root bone or mesh can invalidate the clone's bone binding, so re-assign the bones in that case too
        bool rebind = bonesChanged;
        if (c.rootBone != s.rootBone) { c.rootBone = s.rootBone; rebind = true; }
        if (c.sharedMesh != s.sharedMesh) { c.sharedMesh = s.sharedMesh; rebind = true; }
        if (rebind) c.bones = sb;

        if (c.updateWhenOffscreen != s.updateWhenOffscreen) c.updateWhenOffscreen = s.updateWhenOffscreen;
        if (c.localBounds != s.localBounds) c.localBounds = s.localBounds;
    }

    private static bool SameBones(Transform[] a, Transform[] b)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.SameBones", 2d)) ModLog.Every("Entry.SameBones", 2d, $"Entry.SameBones(a={a}, b={b})");
        if (ReferenceEquals(a, b)) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.SameBones:363", 2d)) ModLog.Every("Entry.SameBones:363", 2d, $"Entry.SameBones: returns true (line 363) - inputs (a={a}, b={b})"); return true; }
        if (a == null || b == null || a.Length != b.Length) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.SameBones:364", 2d)) ModLog.Every("Entry.SameBones:364", 2d, $"Entry.SameBones: returns false (line 364) - inputs (a={a}, b={b})"); return false; }
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i]) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.SameBones:366", 2d)) ModLog.Every("Entry.SameBones:366", 2d, $"Entry.SameBones: returns false (line 366) - inputs (a={a}, b={b})"); return false; }
        { if (RuleLog.IsOn() && ModLog.IsDue("Entry.SameBones:367", 2d)) ModLog.Every("Entry.SameBones:367", 2d, $"Entry.SameBones: returns true (line 367) - inputs (a={a}, b={b})"); return true; }
    }

    private void SyncEnabled()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.SyncEnabled", 2d)) ModLog.Every("Entry.SyncEnabled", 2d, $"Entry.SyncEnabled() - outlines={_entries.Count}, in range={_wasInRange}");
        for (int i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];
            if (e.Source == null) continue;
            bool on = e.Source.enabled;
            if (e.Clear != null) e.Clear.enabled = on;
            if (e.Mask != null) e.Mask.enabled = on;
            if (e.Hull != null) e.Hull.enabled = on;
        }
    }

    // ---- diagnostics (verbose logging only) ----

    private void CheckVisibility()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.CheckVisibility", 2d)) ModLog.Every("Entry.CheckVisibility", 2d, $"Entry.CheckVisibility() - outlines={_entries.Count}, culled streak={_culledStreak}");
        if (_entries.Count == 0) { _diagArmed = false; _culledStreak = 0; { if (RuleLog.IsOn() && ModLog.IsDue("Entry.CheckVisibility:389", 2d)) ModLog.Every("Entry.CheckVisibility:389", 2d, $"Entry.CheckVisibility: returns (line 389) - when _entries.Count == 0: _entries.Count={(_entries.Count)}"); return; } }
        if (!FFLog.IsVerbose) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.CheckVisibility:390", 2d)) ModLog.Every("Entry.CheckVisibility:390", 2d, $"Entry.CheckVisibility: returns (line 390) - when !FFLog.IsVerbose: FFLog.IsVerbose={(FFLog.IsVerbose)}"); return; }

        if (Time.time >= _nextVisCheck)
        {
            _nextVisCheck = Time.time + 2f;

            bool culled = false;
            string who = null;
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Source == null || !e.Source.enabled || !e.Source.isVisible) continue;
                if ((e.Hull != null && !e.Hull.isVisible) || (e.Mask != null && !e.Mask.isVisible))
                {
                    culled = true;
                    who = e.Source.name;
                    break;
                }
            }

            _culledStreak = culled ? _culledStreak + 1 : 0;
            if (_culledStreak >= 3)
                FFLog.Every("glow-culled", 30f,
                    "Glow: renderer '" + who + "' is visible but its outline clone is not (culled? layer/bounds/camera mask)");
        }

        if (!_diagArmed) { _diagArmed = true; _nextDiag = Time.time + 1.5f; { if (RuleLog.IsOn() && ModLog.IsDue("Entry.CheckVisibility:416", 2d)) ModLog.Every("Entry.CheckVisibility:416", 2d, $"Entry.CheckVisibility: returns (line 416) - when !_diagArmed: _diagArmed={(_diagArmed)}"); return; } }
        if (Time.time < _nextDiag) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.CheckVisibility:417", 2d)) ModLog.Every("Entry.CheckVisibility:417", 2d, $"Entry.CheckVisibility: returns (line 417) - when Time.time < _nextDiag: Time.time={(Time.time)}, _nextDiag={(_nextDiag)}"); return; }
        _nextDiag = Time.time + 10f;
        DumpState();
    }

    private void DumpState()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.DumpState", 2d)) ModLog.Every("Entry.DumpState", 2d, $"Entry.DumpState() - outlines={_entries.Count}, target={(_target != null ? _target.name : "<none>")}");
        try
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            FFLog.Verbose("GlowDiag: pipeline=" + (rp == null ? "Built-in" : rp.name) +
                ", gfx=" + SystemInfo.graphicsDeviceType + ", MSAA=" + QualitySettings.antiAliasing +
                ", color=" + ModSettings.GlowColor.Value + ", intensity=" + ModSettings.GetGlowIntensity() +
                ", width=" + ModSettings.GlowWidth.Value + ", throughWalls=" + ModSettings.GlowThroughWalls.Value);

            var cam = Camera.main;
            if (cam == null) FFLog.Verbose("GlowDiag: Camera.main is null");
            else FFLog.Verbose("GlowDiag: camera '" + cam.name + "' cullingMask=" + cam.cullingMask +
                ", HDR=" + cam.allowHDR + ", MSAA=" + cam.allowMSAA + ", path=" + cam.actualRenderingPath +
                ", targetTexture=" + (cam.targetTexture != null ? cam.targetTexture.width + "x" + cam.targetTexture.height + " depth=" + cam.targetTexture.depth : "none"));

            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Source == null) continue;
                FFLog.Verbose("GlowDiag: '" + e.Source.name + "' " + e.Source.GetType().Name +
                    " layer=" + e.Source.gameObject.layer + (cam != null ? " (camera sees layer: " + (((cam.cullingMask >> e.Source.gameObject.layer) & 1) == 1) + ")" : "") +
                    " enabled=" + e.Source.enabled + " visible=" + e.Source.isVisible);
                DumpClone("clear", e.Clear);
                DumpClone("mask ", e.Mask);
                DumpClone("hull ", e.Hull);
            }
        }
        catch (Exception ex)
        {
            if (ModLog.IsDue("GlowManager.catch:451", 5d)) ModLog.Every("GlowManager.catch:451", 5d, $"GlowManager: caught {ex.GetType().FullName}: {ex.Message} (line 451) - the step is skipped this time and tried again later");
            FFLog.ErrorThrottled("Glow.Diag", "Glow diagnostics failed", ex);
        }
    }

    private static void DumpClone(string tag, Renderer r)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.DumpClone", 2d)) ModLog.Every("Entry.DumpClone", 2d, $"Entry.DumpClone(tag={tag}, r={r})");
        if (r == null) { FFLog.Verbose("GlowDiag:    " + tag + " <missing>"); { if (RuleLog.IsOn() && ModLog.IsDue("Entry.DumpClone:460", 2d)) ModLog.Every("Entry.DumpClone:460", 2d, $"Entry.DumpClone: returns (line 460) - inputs (tag={tag}, r={r})"); return; } }
        var m = r.sharedMaterial;
        FFLog.Verbose("GlowDiag:    " + tag + " activeInHierarchy=" + r.gameObject.activeInHierarchy +
            " enabled=" + r.enabled + " visible=" + r.isVisible + " layer=" + r.gameObject.layer +
            " queue=" + (m != null ? m.renderQueue.ToString() : "?") +
            " bounds(center=" + r.bounds.center + ", size=" + r.bounds.size + ")");
    }

    // ---- cleanup ----

    private void ClearOutlines()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.ClearOutlines", 2d)) ModLog.Every("Entry.ClearOutlines", 2d, $"Entry.ClearOutlines() - outlines={_entries.Count}");
        if (_entries.Count > 0) FFLog.Verbose("Glow: clearing " + _entries.Count + " outline entries");
        foreach (var e in _entries)
        {
            if (e.Clear != null) Destroy(e.Clear.gameObject);
            if (e.Mask != null) Destroy(e.Mask.gameObject);
            if (e.Hull != null) Destroy(e.Hull.gameObject);
        }
        _entries.Clear();
        _nextRescan = 0f;
    }

    private void OnDestroy()
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"Entry.OnDestroy() - outlines={_entries.Count}, materials={(_hullMat != null)}");
        FFLog.Verbose("Glow: OnDestroy");
        ClearOutlines();
        if (_clearMat != null) Destroy(_clearMat);
        if (_maskMat != null) Destroy(_maskMat);
        if (_hullMat != null) Destroy(_hullMat);
    }
}
