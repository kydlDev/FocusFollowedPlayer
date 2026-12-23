// PatchInstaller.cs - Applies and removes the mod's Harmony patches (patching lives in Integrations/Harmony)

using System.Reflection;
using FocusFollowedPlayer.Core;
using HarmonyLib;
using KydlCore.Common;

namespace FocusFollowedPlayer.Patches;

/// <summary>Applies and removes the mod's Harmony patches (patching lives in Integrations/Harmony).</summary>
internal static class PatchInstaller
{
    /// <summary>
    ///     Applies every [HarmonyPatch] class of this assembly. Expected outcome: true when the patching ran without an
    ///     exception.
    /// </summary>
    internal static bool Apply(string harmonyId, Assembly assembly)
    {
        try
        {
            var harmony = new Harmony(harmonyId);
            harmony.PatchAll(assembly);
            int count = 0;
            foreach (MethodBase m in harmony.GetPatchedMethods())
            {
                count++;
                ModLog.Verbose("PatchInstaller: patched " + m.DeclaringType + "." + m.Name);
            }

            ModLog.Verbose("PatchInstaller: Harmony patched " + count + " method(s)");
            return true;
        }
        catch (HarmonyException e)
        {
            ModLog.Error("PatchInstaller: Harmony PatchAll failed - the health bar hiding, portal alerts and follow " +
                         "pings may not work. " + e.GetType().Name + ": " + e.Message);
            return false;
        }
    }

    /// <summary>Removes the patches again (mod unload). Expected outcome: true when they were removed.</summary>
    internal static bool Remove(string harmonyId)
    {
        try
        {
            new Harmony(harmonyId).UnpatchSelf();
            if (RuleLog.IsOn())
            {
                ModLog.Every("PatchInstaller.Remove:38", RuleLog.StatusSeconds, $"PatchInstaller.Remove: returns " +
                    $"true - inputs (harmonyId={harmonyId})");
            }

            return true;
        }
        catch (HarmonyException e)
        {
            ModLog.Warn("PatchInstaller: unpatching failed: " + e.Message);
            return false;
        }
    }
}
