using System;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using UnityEngine;
using UnityEngine.Rendering;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Glow;

/// <summary>
/// The renderer-clone helpers of the glow (split out of GlowManager, release gate G04): which renderers are outlined,
/// how a "clear" / "mask" / "hull" clone is made and how its bones follow the source.
/// </summary>
internal static class GlowClones
{
    internal static bool Eligible(Renderer r)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.Eligible", 2d)) ModLog.Every("Entry.Eligible", 2d, $"Entry.Eligible(r={r})");
        if (!(r is SkinnedMeshRenderer) && !(r is MeshRenderer)) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Eligible:278", 2d)) ModLog.Every("Entry.Eligible:278", 2d, $"Entry.Eligible: returns false (line 278) - inputs (r={r})"); return false; }
        if (r.name.StartsWith(Plugin.ObjPrefix, StringComparison.Ordinal)) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Eligible:279", 2d)) ModLog.Every("Entry.Eligible:279", 2d, $"Entry.Eligible: returns false (line 279) - inputs (r={r})"); return false; }
        if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Eligible:280", 2d)) ModLog.Every("Entry.Eligible:280", 2d, $"Entry.Eligible: returns false (line 280) - inputs (r={r})"); return false; }
        { if (RuleLog.IsOn() && ModLog.IsDue("Entry.Eligible:281", 2d)) ModLog.Every("Entry.Eligible:281", 2d, $"Entry.Eligible: returns true (line 281) - inputs (r={r})"); return true; }
    }

    internal static Renderer CreateClone(Renderer src, Material mat, string name)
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
            if (smr.sharedMesh == null) { UnityEngine.Object.Destroy(go); { if (RuleLog.IsOn() && ModLog.IsDue("Entry.CreateClone:297", 2d)) ModLog.Every("Entry.CreateClone:297", 2d, $"Entry.CreateClone: returns null (line 297) - inputs (src={src}, mat={mat}, name={name})"); return null; } }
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
            if (mf == null || mf.sharedMesh == null) { UnityEngine.Object.Destroy(go); { if (RuleLog.IsOn() && ModLog.IsDue("Entry.CreateClone:310", 2d)) ModLog.Every("Entry.CreateClone:310", 2d, $"Entry.CreateClone: returns null (line 310) - inputs (src={src}, mat={mat}, name={name})"); return null; } }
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

    internal static void Apply(SkinnedMeshRenderer c, SkinnedMeshRenderer s, Transform[] sb, bool bonesChanged)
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

    internal static bool SameBones(Transform[] a, Transform[] b)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("Entry.SameBones", 2d)) ModLog.Every("Entry.SameBones", 2d, $"Entry.SameBones(a={a}, b={b})");
        if (ReferenceEquals(a, b)) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.SameBones:363", 2d)) ModLog.Every("Entry.SameBones:363", 2d, $"Entry.SameBones: returns true (line 363) - inputs (a={a}, b={b})"); return true; }
        if (a == null || b == null || a.Length != b.Length) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.SameBones:364", 2d)) ModLog.Every("Entry.SameBones:364", 2d, $"Entry.SameBones: returns false (line 364) - inputs (a={a}, b={b})"); return false; }
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i]) { if (RuleLog.IsOn() && ModLog.IsDue("Entry.SameBones:366", 2d)) ModLog.Every("Entry.SameBones:366", 2d, $"Entry.SameBones: returns false (line 366) - inputs (a={a}, b={b})"); return false; }
        { if (RuleLog.IsOn() && ModLog.IsDue("Entry.SameBones:367", 2d)) ModLog.Every("Entry.SameBones:367", 2d, $"Entry.SameBones: returns true (line 367) - inputs (a={a}, b={b})"); return true; }
    }
}
