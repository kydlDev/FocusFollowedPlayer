using System;
using FocusFollowedPlayer.Portals;
using HarmonyLib;
using FocusFollowedPlayer.Bootstrap;
using FocusFollowedPlayer.Configuration;

namespace FocusFollowedPlayer.Patches
{
    // Detects that the LOCAL player really went through a portal (TeleportWorld.Teleport has several early
    // returns: blocked, not teleportable, no target...). Success = not teleporting before, teleporting after.
    [HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Teleport))]
    internal static class TeleportWorld_Teleport_Patch
    {
        private static void Prefix(Player __0, out bool __state)
        {
            __state = __0 != null && __0.IsTeleporting();
        }

        private static void Postfix(TeleportWorld __instance, Player __0, bool __state)
        {
            try
            {
                if (__state || __0 == null || __0 != Player.m_localPlayer) return;
                if (!__0.IsTeleporting()) return;

                string tag = "";
                var nview = __instance.GetComponent<ZNetView>();   // TeleportWorld.m_nview is private
                var zdo = nview != null && nview.IsValid() ? nview.GetZDO() : null;
                if (zdo != null) tag = zdo.GetString(ZDOVars.s_tag, "");
                tag = PortalTracker.Sanitize(tag);   // portal names may contain <color> etc. (own helper: the game's one is not available in every version)

                PortalTracker.OnLocalPortalUsed(tag);
            }
            catch (Exception ex)
            {
                FFLog.ErrorThrottled("PortalPatch", "TeleportWorld.Teleport postfix failed", ex);
            }
        }
    }
}
