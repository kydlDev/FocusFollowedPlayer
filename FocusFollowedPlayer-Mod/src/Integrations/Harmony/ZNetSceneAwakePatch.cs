// ZNetSceneAwakePatch.cs - Registers the mod's messages once the game can send them (ZNetScene.Awake)

using System;
using HarmonyLib;
using KydlCore.Common;

namespace FocusFollowedPlayer.Patches;

/// <summary>Registers the mod's messages once the game can send them (ZNetScene.Awake).</summary>
[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class ZNetScene_Awake_Patch
{
    internal static void Postfix()
    {
        try
        {
            if (ZRoutedRpc.instance != null)
            {
                PublicPositionSync.Register();
            }
            else
            {
                ModLog.Warn($"ZNetScene_Awake_Patch.Postfix: messages={ZRoutedRpc.instance != null}, no following");
            }
        }
        catch (Exception ex)
        {
            if (RareErrors.IsDue("ZNetScene_Awake_Patch.Postfix"))
            {
                ModLog.Error($"ZNetScene_Awake_Patch.Postfix: caught {ex.GetType().FullName}: {ex.Message}, " +
                             $"skipped this time {ex.StackTrace}");
            }
        }
    }
}
