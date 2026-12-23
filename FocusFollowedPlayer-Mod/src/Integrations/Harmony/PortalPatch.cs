// PortalPatch.cs - Did this player really go through a portal? TeleportWorld.Teleport gives up for ...

using System;
using FocusFollowedPlayer.Portals;
using HarmonyLib;
using KydlCore.Common;

namespace FocusFollowedPlayer.Patches;

/// <summary>
///     Did this player really go through a portal? TeleportWorld.Teleport gives up for several reasons (blocked, no
///     target ...), so "not teleporting before, teleporting after" is the sign.
/// </summary>
[HarmonyPatch(typeof(TeleportWorld), nameof(TeleportWorld.Teleport))]
internal static class TeleportWorld_Teleport_Patch
{
    internal static void Prefix(Player __0, out bool __state)
    {
        __state = __0 != null && __0.IsTeleporting();
        ModLog.Verbose($"TeleportWorld_Teleport_Patch.Prefix: {__0}, already teleporting={__state}");
    }

    internal static void Postfix(TeleportWorld __instance, Player __0, bool __state)
    {
        try
        {
            bool went = !__state && __0 != null && __0 == Player.m_localPlayer && __0.IsTeleporting();
            ModLog.Verbose($"TeleportWorld_Teleport_Patch.Postfix: {__0} went through={went}");
            if (went)
            {
                ZNetView view = __instance.GetComponent<ZNetView>();
                string name = view != null && view.IsValid() ? view.GetZDO().GetString(ZDOVars.s_tag) : "";
                PortalTracker.OnLocalPortalUsed(name);
            }
        }
        catch (Exception ex)
        {
            if (RareErrors.IsDue("TeleportWorld_Teleport_Patch.Postfix"))
            {
                ModLog.Error($"TeleportWorld_Teleport_Patch.Postfix: caught {ex.GetType().FullName}: {ex.Message}, " +
                             $"skipped this time {ex.StackTrace}");
            }
        }
    }
}
