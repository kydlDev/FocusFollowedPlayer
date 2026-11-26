using BepInEx.Configuration;
using FocusFollowedPlayer.Core;
using KydlCore.Common;

namespace FocusFollowedPlayer.Configuration;

/// <summary>Descriptions that carry the F1 order tag. <see cref="First"/> = top of its category, <see cref="Last"/> = bottom of it.</summary>
internal static class ConfigOrder
{
    public const int FirstOrder = 1000, LastOrder = -1000;

    public static ConfigDescription First(string description)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ConfigOrder.First(description={description})");
        { var returnedAt15 = new ConfigDescription(description, null, new ConfigurationManagerAttributes { Order = FirstOrder }); if (RuleLog.IsOn()) ModLog.Verbose($"ConfigOrder.First: returns {returnedAt15} (line 15)"); return returnedAt15; }
    }

    public static ConfigDescription Last(string description)
    {
        if (RuleLog.IsOn()) ModLog.Verbose($"ConfigOrder.Last(description={description})");
        { var returnedAt21 = new ConfigDescription(description, null, new ConfigurationManagerAttributes { Order = LastOrder }); if (RuleLog.IsOn()) ModLog.Verbose($"ConfigOrder.Last: returns {returnedAt21} (line 21)"); return returnedAt21; }
    }
}