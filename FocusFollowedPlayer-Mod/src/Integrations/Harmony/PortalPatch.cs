using System;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Portals;
using HarmonyLib;
using FocusFollowedPlayer.Core;
using FocusFollowedPlayer.Features.Notifications.Domain;
using KydlCore.Common;

namespace FocusFollowedPlayer.Patches;

// Detects that the LOCAL player really went through a portal (TeleportWorld.Teleport has several early returns:
// blocked, not teleportable, no target...). Success = not teleporting before, teleporting after.
[HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Teleport))]
internal static class TeleportWorld_Teleport_Patch
{
    private static void Prefix(Player __0, out bool __state)
    {
        if (RuleLog.IsOn()) ModLog.Every("TeleportWorld_Teleport_Patch.Prefix", RuleLog.StatusSeconds, $"TeleportWorl" +
            $"d_Teleport_Patch.Prefix(__0={__0})");
        __state = __0 != null && __0.IsTeleporting();
    }

    private static void Postfix(TeleportWorld __instance, Player __0, bool __state)
    {
        if (RuleLog.IsOn()) ModLog.Every("TeleportWorld_Teleport_Patch.Postfix", RuleLog.StatusSeconds, $"TeleportWor" +
            $"ld_Teleport_Patch.Postfix(__instance={__instance}, __0={__0}, __state={__state})");
        try
        {
            if (__state || __0 == null || __0 != Player.m_localPlayer)
            {
                if (RuleLog.IsOn()) ModLog.Every("TeleportWorld_Teleport_Patch.Postfix:2" +
                    "7", RuleLog.StatusSeconds, $"TeleportWorld_Teleport_Patch.Postfix: returns - inputs " +
                        $"(__instance={__instance}, __0={__0}, __state={__state})");
                return;
            }
            if (!__0.IsTeleporting())
            {
                if (RuleLog.IsOn()) ModLog.Every("TeleportWorld_Teleport_Patch.Postfix:2" +
                    "8", RuleLog.StatusSeconds, $"TeleportWorld_Teleport_Patch.Postfix: returns - inputs " +
                        $"(__instance={__instance}, __0={__0}, __state={__state})");
                return;
            }

            string tag = "";
            var nview = __instance.GetComponent<ZNetView>();   // TeleportWorld.m_nview is private
            var zdo = nview != null && nview.IsValid() ? nview.GetZDO() : null;
            if (zdo != null) tag = zdo.GetString(ZDOVars.s_tag, "");
            tag = PortalName.Clean(tag);
            // portal names may contain <color> etc. (own helper: the game's one is not available in every version)

            PortalTracker.OnLocalPortalUsed(tag);
        }
        catch (Exception ex)
        {
            if (RuleLog.IsOn()) ModLog.Every("PortalPatch.catch:38", RuleLog.StatusSeconds, $"PortalPatch: caught " +
                $"{ex.GetType().FullName}: {ex.Message} - the step is skipped this time and tried again later");
            FFLog.ErrorThrottled("PortalPatch", "TeleportWorld.Teleport postfix failed", ex);
        }
    }
}
