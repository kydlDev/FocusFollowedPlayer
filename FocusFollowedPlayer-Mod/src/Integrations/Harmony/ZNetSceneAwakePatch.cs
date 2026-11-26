using System;
using HarmonyLib;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Patches;

/// <summary>Registers the follow-request RPC once the game's RPC router exists (ZNetScene.Awake).</summary>
[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class ZNetScene_Awake_Patch
{
    private static void Postfix()
    {
        if (RuleLog.IsOn() && ModLog.IsDue("ZNetScene_Awake_Patch.Postfix", 2d)) ModLog.Every("ZNetScene_Awake_Patch.Postfix", 2d, $"ZNetScene_Awake_Patch.Postfix() - routed rpc={(ZRoutedRpc.instance != null)}");
        try
        {
            if (ZRoutedRpc.instance != null)
                PublicPositionSync.Register();
            else
                FFLog.Warn("ZNetScene.Awake: ZRoutedRpc.instance is null, RPC not registered");
        }
        catch (Exception ex)
        {
            if (ModLog.IsDue("ZNetSceneAwakePatch.catch:22", 5d)) ModLog.Every("ZNetSceneAwakePatch.catch:22", 5d, $"ZNetSceneAwakePatch: caught {ex.GetType().FullName}: {ex.Message} (line 22) - the step is skipped this time and tried again later");
            FFLog.Error("ZNetScene.Awake postfix failed", ex);
        }
    }
}
