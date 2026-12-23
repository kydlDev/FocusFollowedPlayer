using System;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using HarmonyLib;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Patches;
// kydl:read-only-observer - this file only READS players (name, position, health bar) to choose what to show; it never
// moves, commands or spawns a creature, so FlightRecorder.Track is not needed (PROJECT_RULES 28).

// EnemyHud.UpdateHuds destroys/skips the hud when TestShow returns false.
[HarmonyPatch(typeof(EnemyHud), "TestShow")]
internal static class EnemyHud_TestShow_Patch
{
    private static void Postfix(Character c, ref bool __result)
    {
        if (RuleLog.IsOn()) ModLog.Every("EnemyHud_TestShow_Patch.Postfix", RuleLog.StatusSeconds, $"EnemyHud_TestSho" +
            $"w_Patch.Postfix(c={c}, __result={__result})");
        try
        {
            if (__result && c != null && FollowManager.ShouldHide(c))
                __result = false;
        }
        catch (Exception ex)
        {
            if (RuleLog.IsOn()) ModLog.Every("EnemyHudPatch.catch:22", RuleLog.StatusSeconds, $"EnemyHudPatch: " +
                $"caught {ex.GetType().FullName}: {ex.Message} - the step is skipped this time and tried again later");
            FFLog.ErrorThrottled("EnemyHud.TestShow", "EnemyHud.TestShow postfix failed", ex);
        }
    }
}
