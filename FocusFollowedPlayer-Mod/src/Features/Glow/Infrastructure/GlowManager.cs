using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;

namespace FocusFollowedPlayer.Glow
{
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
            if (_loadFailed) return;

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

                if (_target == null) return;

                // beyond the glow range the glow is off (the arrow takes over)
                if (!InGlowRange(_target))
                {
                    if (_wasInRange) SetClonesEnabled(false);
                    _wasInRange = false;
                    return;
                }
                _wasInRange = true;

                if (!EnsureMaterials()) return;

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
                FFLog.ErrorThrottled("Glow.Update", "Glow update failed", ex);
            }
        }

        private bool InGlowRange(Component target)
        {
            var local = Player.m_localPlayer;
            if (local == null || target == null) return false;
            // AllowGlowAtAnyDistance overrides the glow distance (and the sync setting). The arrow keeps its own range.
            if (ModSettings.AllowGlowAtAnyDistance.Value)
            {
                _rangeGate.Reset();
                return true;
            }
            // real distance + dead zone around the limit: the arrow decides the same way, so near the limit
            // neither of them flickers on/off
            float distance = Vector3.Distance(local.transform.position, target.transform.position);
            return _rangeGate.Evaluate(distance, ModSettings.GlowRange());
        }

        private void SetClonesEnabled(bool on)
        {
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
            if (c == null) return "<none>";
            var p = c as Player;
            return p != null ? p.GetPlayerName() : c.name;
        }

        // ---- target ----

        private Component FindTarget()
        {
            var name = ModSettings.FollowedPlayer.Value;
            if (string.IsNullOrEmpty(name)) return null;

            // cached target only while it is still the followed player (else the old glow lingers after switching/stopping)
            var cached = _target as Player;
            if (cached != null && Time.time < _nextFind && cached.GetPlayerName() == name) return cached;
            _nextFind = Time.time + FindInterval;

            foreach (var p in Player.GetAllPlayers())
            {
                if (p == null || p == Player.m_localPlayer) continue;
                if (p.GetPlayerName() == name) return p;
            }

            if (FFLog.IsVerbose) FFLog.Every("glow-notloaded", 15f, "Glow: followed player '" + name + "' is not loaded nearby, no glow");
            return null;
        }

        // ---- materials / bundle ----

        private bool EnsureMaterials()
        {
            if (_hullMat != null && _maskMat != null && _clearMat != null) return true;

            var shader = ShaderProvider.Get();
            if (shader == null)
            {
                _loadFailed = true;
                FFLog.Error("Glow: outline shader unavailable, glow disabled until restart");
                return false;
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
            return true;
        }

        private void UpdateMaterials()
        {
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
            for (int i = 0; i < _entries.Count; i++)
                if (_entries[i].Source == r) return true;
            return false;
        }

        private static bool Eligible(Renderer r)
        {
            if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer)) return false;
            if (r.name.StartsWith(Plugin.ObjPrefix, StringComparison.Ordinal)) return false;
            if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) return false;
            return true;
        }

        private static Renderer CreateClone(Renderer src, Material mat, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(src.transform, false);
            go.layer = src.gameObject.layer;

            Renderer clone;
            int subMeshes;

            var smr = src as SkinnedMeshRenderer;
            if (smr != null)
            {
                if (smr.sharedMesh == null) { Destroy(go); return null; }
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
                if (mf == null || mf.sharedMesh == null) { Destroy(go); return null; }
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
            return clone;
        }

        private static void RefreshBones(Entry e)
        {
            var s = e.Source as SkinnedMeshRenderer;
            if (s == null) return;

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
            if (c == null) return;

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
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        private void SyncEnabled()
        {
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
            if (_entries.Count == 0) { _diagArmed = false; _culledStreak = 0; return; }
            if (!FFLog.IsVerbose) return;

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

            if (!_diagArmed) { _diagArmed = true; _nextDiag = Time.time + 1.5f; return; }
            if (Time.time < _nextDiag) return;
            _nextDiag = Time.time + 10f;
            DumpState();
        }

        private void DumpState()
        {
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
                FFLog.ErrorThrottled("Glow.Diag", "Glow diagnostics failed", ex);
            }
        }

        private static void DumpClone(string tag, Renderer r)
        {
            if (r == null) { FFLog.Verbose("GlowDiag:    " + tag + " <missing>"); return; }
            var m = r.sharedMaterial;
            FFLog.Verbose("GlowDiag:    " + tag + " activeInHierarchy=" + r.gameObject.activeInHierarchy +
                " enabled=" + r.enabled + " visible=" + r.isVisible + " layer=" + r.gameObject.layer +
                " queue=" + (m != null ? m.renderQueue.ToString() : "?") +
                " bounds(center=" + r.bounds.center + ", size=" + r.bounds.size + ")");
        }

        // ---- cleanup ----

        private void ClearOutlines()
        {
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
            FFLog.Verbose("Glow: OnDestroy");
            ClearOutlines();
            if (_clearMat != null) Destroy(_clearMat);
            if (_maskMat != null) Destroy(_maskMat);
            if (_hullMat != null) Destroy(_hullMat);
        }
    }
}
