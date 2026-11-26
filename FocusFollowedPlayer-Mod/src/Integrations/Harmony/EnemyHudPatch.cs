using System;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using HarmonyLib;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Patches;
// kydl:read-only-observer - this file only READS players (name, position, health bar) to choose what to show; it never moves, commands or spawns a creature, so FlightRecorder.Track is not needed (PROJECT_RULES 28).

// EnemyHud.UpdateHuds destroys/skips the hud when TestShow returns false.
[HarmonyPatch(typeof(EnemyHud), "TestShow")]
internal static class EnemyHud_TestShow_Patch
{
    private static void Postfix(Character c, ref bool __result)
    {
        if (RuleLog.IsOn() && ModLog.IsDue("EnemyHud_TestShow_Patch.Postfix", 2d)) ModLog.Every("EnemyHud_TestShow_Patch.Postfix", 2d, $"EnemyHud_TestShow_Patch.Postfix(c={c}, __result={__result})");
        try
        {
            if (__result && c != null && FollowManager.ShouldHide(c))
                __result = false;
        }
        catch (Exception ex)
        {
            if (ModLog.IsDue("EnemyHudPatch.catch:22", 5d)) ModLog.Every("EnemyHudPatch.catch:22", 5d, $"EnemyHudPatch: caught {ex.GetType().FullName}: {ex.Message} (line 22) - the step is skipped this time and tried again later");
            FFLog.ErrorThrottled("EnemyHud.TestShow", "EnemyHud.TestShow postfix failed", ex);
        }
    }
}
