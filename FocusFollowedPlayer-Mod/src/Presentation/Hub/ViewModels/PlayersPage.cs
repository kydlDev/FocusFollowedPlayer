using System.Collections.Generic;
using FocusFollowedPlayer.Configuration;
using FocusFollowedPlayer.Portals;
using KydlCore;
using KydlCore.Features.Hub.Contracts;

namespace FocusFollowedPlayer.Presentation.Hub.ViewModels
{
    /// <summary>
    /// What the hub's Players tab shows (KydlCore draws it): who is followed, and a table of the other players online with a Follow / Unfollow
    /// button, their status and the portal they took. The builder is called again every few seconds, so the list follows the players who join and leave.
    /// </summary>
    internal static class PlayersPage
    {
        /// <summary>Builds the page from the live game state. Expected outcome: a page (never null), also while no world is loaded.</summary>
        internal static KyPage Build()
        {
            string followed = ModSettings.FollowedPlayer.Value ?? "";
            var names = new List<string>(FollowManager.GetOtherPlayerNames());
            var page = new KyPage();

            var top = page.Section("Following");
            string pending;
            string portalInfo = followed.Length > 0 && ModSettings.Active && PortalTracker.TryGetPending(followed, out pending)
                ? "  |  Portal: " + PortalTracker.Display(pending) : "";
            top.Value("Followed player", followed.Length == 0 ? "Nobody" : followed + "  (" + FollowManager.GetStatus(followed).Describe() + ")" + portalInfo);
            if (followed.Length > 0) top.Button("Stop following", () => FollowManager.SetFollowed(""));

            var online = page.Section("Players online");
            if (names.Count == 0)
            {
                online.Note("No other players online.");
            }
            else
            {
                var rows = new List<IList<KyCell>>();
                foreach (string name in names)
                {
                    string n = name;
                    bool isFollowed = n == followed;
                    string portal;
                    string portalText = ModSettings.Active && PortalTracker.TryGetPending(n, out portal) ? "Portal: " + PortalTracker.Display(portal) : "";
                    rows.Add(new List<KyCell>
                    {
                        KyCell.Label(n),
                        KyCell.Label(FollowManager.GetStatus(n).Describe()),
                        KyCell.Label(portalText),
                        KyCell.Button(isFollowed ? "Unfollow" : "Follow", () => FollowManager.SetFollowed(isFollowed ? "" : n))
                    });
                }
                online.Table(new[] { "Player", "Status", "Portal", "" }, rows);
            }
            online.Note("Follow a player to hide the other health bars and get the glow and arrow on them. Follow again to stop.");

            // the page is rebuilt when this text changes (the status / portal cells update in place without it)
            page.State = followed + "|" + string.Join(",", names.ToArray());
            return page;
        }
    }
}
