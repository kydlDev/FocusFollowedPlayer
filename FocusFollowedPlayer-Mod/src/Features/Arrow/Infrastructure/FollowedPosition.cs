using FocusFollowedPlayer.Core;
using KydlCore.Common;
using UnityEngine;

namespace FocusFollowedPlayer.Arrow;

/// <summary>
///     Where the followed player is: the loaded player object, else the map position the server shares (it needs
///     "public position" on that player's side).
/// </summary>
internal sealed class FollowedPosition
{
    private const float MapPollSeconds = 0.5f;

    private string _mapName;
    private Vector3 _mapPosition;
    private bool _mapValid;
    private float _nextMapPoll;
    private string _warnedFor;

    /// <summary>True: the player's object is loaded here, so the glow can show it.</summary>
    internal bool Loaded { get; private set; }

    /// <summary>Expected outcome: true with the position when one is known.</summary>
    internal bool TryGet(string name, out Vector3 position)
    {
        Player loaded = null;
        foreach (Player player in Player.GetAllPlayers())
        {
            if (player != null && player != Player.m_localPlayer && player.GetPlayerName() == name)
            {
                loaded = player;
            }
        }

        Loaded = loaded != null;
        if (Loaded)
        {
            position = loaded.transform.position;
        }
        else
        {
            PollMap(name);
            position = _mapPosition;
        }

        bool known = Loaded || _mapValid;
        if (RuleLog.IsOn())
        {
            ModLog.Every("FollowedPosition.TryGet", RuleLog.StatusSeconds,
                $"FollowedPosition.TryGet: returns {known} for '{name}', loaded={Loaded}, at {position}");
        }

        return known;
    }

    /// <summary>Nobody is followed any more: a later lost position is worth a new warning.</summary>
    internal void Forget()
    {
        if (RuleLog.IsOn())
        {
            ModLog.Every("FollowedPosition.Forget", RuleLog.StatusSeconds,
                $"FollowedPosition.Forget: warned for '{_warnedFor}'");
        }

        _warnedFor = null;
        _mapName = null;
        _mapValid = false;
        Loaded = false;
    }

    private void PollMap(string name)
    {
        // another player than last time is looked up at once: the old answer is not theirs
        bool answered = _mapName == name && Time.time < _nextMapPoll;
        if (answered || ZNet.instance == null)
        {
            if (RuleLog.IsOn())
            {
                ModLog.Every("FollowedPosition.PollMap", RuleLog.StatusSeconds,
                    $"FollowedPosition.PollMap: not now, last answer valid={_mapValid}");
            }

            return;
        }

        _mapName = name;
        _nextMapPoll = Time.time + MapPollSeconds;
        _mapValid = false;
        foreach (ZNet.PlayerInfo info in ZNet.instance.GetPlayerList())
        {
            if (info.m_name == name && info.m_publicPosition)
            {
                _mapPosition = info.m_position;
                _mapValid = true;
                _warnedFor = null;
            }
        }

        if (!_mapValid && _warnedFor != name)
        {
            _warnedFor = name;
            ModLog.Warn($"No position for '{name}'. Player must enable public position (map).");
        }
    }
}
