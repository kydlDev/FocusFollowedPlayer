// PlayersPage.cs - What the hub's Players tab shows (KydlCore draws it): who is followed, and a table of ...

using System.Collections.Generic;
using System.Linq;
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
        IReadOnlyList<string> names = FollowManager.GetOtherPlayerNames();
        var page = new KyPage();
        AddFollowed(page, followed);
        AddOnline(page, names, followed);
        // the page is built anew when this text changes; the cells change in place without it
        page.State = followed + "|" + string.Join(",", names);
        ModLog.Verbose($"PlayersPage.Build: returns the page for '{page.State}'");
        return page;
    }

    /// The upper part: who is followed, their portal, and the button that ends it.
    private static void AddFollowed(KyPage page, string followed)
    {
        KySection top = page.Section(Loc.T("focusfollowedplayer_following"));
        string shown = Loc.T("focusfollowedplayer_nobody");
        if (followed.Length > 0)
        {
            shown = Loc.T("focusfollowedplayer_followed_value", followed, FollowManager.GetStatus(followed).Describe());
            if (ModSettings.Active && PortalTracker.TryGetPending(followed, out string portal))
            {
                shown = Loc.T("focusfollowedplayer_followed_portal", shown, PortalTracker.Display(portal));
            }
        }

        top.Value(Loc.T("focusfollowedplayer_followed"), shown);
        if (followed.Length > 0)
        {
            top.Button(Loc.T("focusfollowedplayer_stop"), () => FollowManager.SetFollowed(""));
        }

        ModLog.Verbose($"PlayersPage.AddFollowed: {shown}");
    }

    private static void AddOnline(KyPage page, IReadOnlyList<string> names, string followed)
    {
        KySection online = page.Section(Loc.T("focusfollowedplayer_online"));
        if (names.Count == 0)
        {
            online.Note(Loc.T("focusfollowedplayer_online_none"));
        }
        else
        {
            string[] titles =
            {
                Loc.T("focusfollowedplayer_col_player"),
                Loc.T("focusfollowedplayer_col_status"),
                Loc.T("focusfollowedplayer_col_portal"),
                ""
            };
            online.Table(titles, names.Select(name => Row(name, name == followed)).ToList());
        }

        online.Note(Loc.T("focusfollowedplayer_online_note"));
        ModLog.Verbose($"PlayersPage.AddOnline: {names.Count} player(s)");
    }

    private static KyCell[] Row(string name, bool isFollowed)
    {
        string portal = ModSettings.Active && PortalTracker.TryGetPending(name, out string taken)
            ? Loc.T("focusfollowedplayer_portal", PortalTracker.Display(taken))
            : "";
        string action = Loc.T(isFollowed ? "focusfollowedplayer_unfollow" : "focusfollowedplayer_follow");
        ModLog.Verbose($"PlayersPage.Row: returns '{name}', '{portal}', '{action}'");
        return new[]
        {
            KyCell.Label(name),
            KyCell.Label(FollowManager.GetStatus(name).Describe()),
            KyCell.Label(portal),
            KyCell.Button(action, () => FollowManager.SetFollowed(isFollowed ? "" : name))
        };
    }
}
