// PlayerStatus.cs - Where the position of a player comes from

using System.Globalization;
using FocusFollowedPlayer.Core;
using KydlCore.Common;
using UnityEngine;

namespace FocusFollowedPlayer;

/// <summary>Where the position of a player comes from.</summary>
public enum PositionSource
{
    None,
    Nearby,
    Map
}

/// <summary>What is known about one other player right now.</summary>
public sealed class PlayerStatus
{
    /// <summary>The player is on the server.</summary>
    public bool Online { get; set; }

    /// <summary>The player does not allow being followed.</summary>
    public bool Denied { get; set; }

    /// <summary>Where the position comes from; None = hidden.</summary>
    public PositionSource Source { get; private set; }

    /// <summary>Metres to this player; -1 = unknown.</summary>
    public float Distance { get; private set; } = -1f;

    /// <summary>The player is there: remembers the source and the distance to this player.</summary>
    internal void See(PositionSource source, Vector3 position)
    {
        Player local = Player.m_localPlayer;
        Source = source;
        Distance = local != null ? Vector3.Distance(local.transform.position, position) : Distance;
        if (RuleLog.IsOn())
        {
            ModLog.Every("PlayerStatus.See", RuleLog.StatusSeconds, $"PlayerStatus.See: {source}, {Distance:0} m");
        }
    }

    /// <summary>Short text for the menu, for example "nearby - 42 m".</summary>
    public string Describe()
    {
        string text;
        if (!Online)
        {
            text = Loc.T("focusfollowedplayer_status_offline");
        }
        else if (Denied)
        {
            text = Loc.T("focusfollowedplayer_status_denied");
        }
        else if (Source == PositionSource.None)
        {
            text = Loc.T("focusfollowedplayer_status_hidden");
        }
        else
        {
            string key = Source == PositionSource.Nearby
                ? "focusfollowedplayer_status_nearby"
                : "focusfollowedplayer_status_map";
            text = Distance < 0f ? Loc.T(key) : Loc.T(key + "_m", Distance.ToString("0", CultureInfo.InvariantCulture));
        }

        ModLog.Verbose($"PlayerStatus.Describe: returns {text}");
        return text;
    }

    public override string ToString()
    {
        string text = $"online={Online}, denied={Denied}, {Source}, {Distance:0} m";
        if (RuleLog.IsOn())
        {
            ModLog.Every("PlayerStatus.ToString", RuleLog.StatusSeconds, $"PlayerStatus.ToString: returns {text}");
        }

        return text;
    }
}
