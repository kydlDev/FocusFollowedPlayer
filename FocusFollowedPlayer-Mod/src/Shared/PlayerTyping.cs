// PlayerTyping.cs - Is the player writing or in a menu, so that keys do not belong to the mod?

using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer;

/// <summary>Is the player writing or in a menu, so that keys do not belong to the mod?</summary>
internal static class PlayerTyping
{
    internal static bool Now()
    {
        bool chat = Chat.instance != null && Chat.instance.HasFocus();
        bool typing = chat || Console.IsVisible() || TextInput.IsVisible() || Menu.IsVisible();
        if (RuleLog.IsOn())
        {
            ModLog.Every("PlayerTyping.Now", RuleLog.StatusSeconds,
                $"PlayerTyping.Now: returns {typing}, chat={chat}, menu={Menu.IsVisible()}");
        }

        return typing;
    }
}
