using System;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using HarmonyLib;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Patches;

// EnemyHud.UpdateHuds destroys/skips the hud when TestShow returns false.
[HarmonyPatch(typeof(EnemyHud), "TestShow")]
internal static class EnemyHud_TestShow_Patch
{
    private static void Postfix(Character c, ref bool __result)
    {
        if (RuleLog.IsOn()) ModLog.Every("EnemyHud_TestShow_Patch.Postfix", 2d, $"EnemyHud_TestShow_Patch.Postfix(c={c}, __result={__result})");
        try
        {
            if (__result && c != null && FollowManager.ShouldHide(c))
                __result = false;
        }
        catch (Exception ex)
        {
            FFLog.ErrorThrottled("EnemyHud.TestShow", "EnemyHud.TestShow postfix failed", ex);
        }
    }
}
