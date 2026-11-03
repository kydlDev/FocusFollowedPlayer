using System;
using HarmonyLib;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;

namespace FocusFollowedPlayer.Patches
{
    // EnemyHud.UpdateHuds destroys/skips the hud when TestShow returns false.
    [HarmonyPatch(typeof(EnemyHud), "TestShow")]
    internal static class EnemyHud_TestShow_Patch
    {
        private static void Postfix(Character c, ref bool __result)
        {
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
}
