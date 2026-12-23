// EnemyHudPatch.cs - The health bars: EnemyHud takes a bar away when TestShow says no

using System;
using FocusFollowedPlayer.Core;
using HarmonyLib;
using KydlCore.Common;

namespace FocusFollowedPlayer.Patches;

// kydl:read-only-observer - this file only READS players (name, position, health bar) to choose what to show; it never
// moves, commands or spawns a creature, so FlightRecorder.Track is not needed (PROJECT_RULES 28).

/// <summary>The health bars: EnemyHud takes a bar away when TestShow says no.</summary>
[HarmonyPatch(typeof(EnemyHud), "TestShow")]
internal static class EnemyHud_TestShow_Patch
{
    internal static void Postfix(Character c, ref bool __result)
    {
        try
        {
            __result = __result && c != null && !FollowManager.ShouldHide(c);
            if (RuleLog.IsOn())
            {
                ModLog.Every("EnemyHud_TestShow_Patch.Postfix", RuleLog.StatusSeconds,
                    $"EnemyHud_TestShow_Patch.Postfix: {c}, shown={__result}");
            }
        }
        catch (Exception ex)
        {
            if (RareErrors.IsDue("EnemyHud_TestShow_Patch.Postfix"))
            {
                ModLog.Error($"EnemyHud_TestShow_Patch.Postfix: caught {ex.GetType().FullName}: {ex.Message}, " +
                             $"skipped this time {ex.StackTrace}");
            }
        }
    }
}
