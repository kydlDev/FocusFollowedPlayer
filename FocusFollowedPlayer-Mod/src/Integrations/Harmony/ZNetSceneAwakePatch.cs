using System;
using HarmonyLib;

namespace FocusFollowedPlayer.Patches
{
    /// <summary>Registers the follow-request RPC once the game's RPC router exists (ZNetScene.Awake).</summary>
    [HarmonyPatch(typeof(ZNetScene), "Awake")]
    internal static class ZNetScene_Awake_Patch
    {
        private static void Postfix()
        {
            try
            {
                if (ZRoutedRpc.instance != null)
                    PublicPositionSync.Register();
                else
                    FFLog.Warn("ZNetScene.Awake: ZRoutedRpc.instance is null, RPC not registered");
            }
            catch (Exception ex)
            {
                FFLog.Error("ZNetScene.Awake postfix failed", ex);
            }
        }
    }
}
