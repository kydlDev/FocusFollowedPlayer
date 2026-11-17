using BepInEx.Configuration;

namespace FocusFollowedPlayer.Configuration;

/// <summary>Descriptions that carry the F1 order tag. <see cref="First"/> = top of its category, <see cref="Last"/> = bottom of it.</summary>
internal static class ConfigOrder
{
    public const int FirstOrder = 1000, LastOrder = -1000;

    public static ConfigDescription First(string description)
    {
        return new ConfigDescription(description, null, new ConfigurationManagerAttributes { Order = FirstOrder });
    }

    public static ConfigDescription Last(string description)
    {
        return new ConfigDescription(description, null, new ConfigurationManagerAttributes { Order = LastOrder });
    }
}