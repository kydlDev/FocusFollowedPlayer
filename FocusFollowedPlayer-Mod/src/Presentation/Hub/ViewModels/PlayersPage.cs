using System.Collections.Generic;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Core;
using FocusFollowedPlayer.Portals;
using KydlCore.Common;
using KydlCore.Features.Hub.Contracts;

namespace FocusFollowedPlayer.Presentation.Hub.ViewModels;

/// <summary>
///     What the hub's Players tab shows (KydlCore draws it): who is followed, and a table of the other players online
///     with a Follow / Unfollow button, their status and the portal they took. The builder is called again every few
///     seconds, so the list follows the players who join and leave.
/// </summary>
internal static class PlayersPage
{
    /// <summary>
    ///     Builds the page from the live game state. Expected outcome: a page (never null), also while no world is
    ///     loaded.
    /// </summary>
    internal static KyPage Build()
    {
        string followed = ModSettings.FollowedPlayer.Value ?? "";
        var names = new List<string>(FollowManager.GetOtherPlayerNames());
        var page = new KyPage();

        KySection top = page.Section(Loc.T("focusfollowedplayer_following"));
        string pending;
        string shown = followed.Length == 0
            ? Loc.T("focusfollowedplayer_nobody")
            : Loc.T("focusfollowedplayer_followed_value", followed, FollowManager.GetStatus(followed).Describe());
        if (followed.Length > 0 && ModSettings.Active && PortalTracker.TryGetPending(followed, out pending))
        {
            shown = Loc.T("focusfollowedplayer_followed_portal", shown, PortalTracker.Display(pending));
        }

        top.Value(Loc.T("focusfollowedplayer_followed"), shown);
        if (followed.Length > 0)
        {
            top.Button(Loc.T("focusfollowedplayer_stop"), () => FollowManager.SetFollowed(""));
        }

        KySection online = page.Section(Loc.T("focusfollowedplayer_online"));
        if (names.Count == 0)
        {
            online.Note(Loc.T("focusfollowedplayer_online_none"));
        }
        else
        {
            var rows = new List<KyCell[]>();
            foreach (string name in names)
            {
                string n = name;
                bool isFollowed = n == followed;
                string portal;
                string portalText = ModSettings.Active && PortalTracker.TryGetPending(n, out portal)
                    ? Loc.T("focusfollowedplayer_portal", PortalTracker.Display(portal))
                    : "";
                rows.Add(new[]
                {
                    KyCell.Label(n),
                    KyCell.Label(FollowManager.GetStatus(n).Describe()),
                    KyCell.Label(portalText),
                    KyCell.Button(isFollowed
                        ? Loc.T("focusfollowedplayer_unfollow")
                        : Loc.T("focusfollowedplayer_follow"), () => FollowManager.SetFollowed(isFollowed ? "" : n))
                });
            }

            online.Table(new[]
            {
                Loc.T("focusfollowedplayer_col_player"), Loc.T("focusfollowedplayer_col_status"),
                Loc.T("focusfollowedplayer_col_portal"), ""
            }, rows);
        }

        online.Note(Loc.T("focusfollowedplayer_online_note"));

        // the page is rebuilt when this text changes (the status / portal cells update in place without it)
        page.State = followed + "|" + string.Join(",", names.ToArray());
        KyPage build = page;
        if (RuleLog.IsOn())
        {
            ModLog.Verbose($"PlayersPage.Build: returns {build}");
        }

        return build;
    }
}
