// PortalName.cs - The rules for portal names. A name can come from another player's game, so it is never ...

using System;
using System.Linq;
using System.Text.RegularExpressions;
using FocusFollowedPlayer.Core;

namespace FocusFollowedPlayer.Features.Notifications.Domain;

/// <summary>
///     The rules for portal names. A name can come from another player's game, so it is never shown as it was received.
/// </summary>
internal static class PortalName
{
    /// <summary>The longest name that is shown.</summary>
    internal const int MaxLength = 64;

    // Applied before the tags are searched, because a changed game could send a huge text. Generous: a normal name with
    // a few colour tags around it is still cut at MaxLength.
    private const int MaxRawLength = 256;

    private static readonly Regex RichTextTag = new("<[^>]*>", RegexOptions.Compiled);

    /// <summary>
    ///     Takes away colour tags, line breaks and other control characters and cuts long names. Expected outcome: a
    ///     name of at most <see cref="MaxLength" /> characters, "" for none.
    /// </summary>
    internal static string Clean(string raw)
    {
        string text = raw ?? "";
        text = text.Length > MaxRawLength ? text.Substring(0, MaxRawLength) : text;
        text = RichTextTag.Replace(text, "");
        text = new string(text.Where(ch => !char.IsControl(ch)).ToArray()).Trim();
        text = text.Length > MaxLength ? text.Substring(0, MaxLength).TrimEnd() : text;
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PortalName.Clean", RuleLog.StatusSeconds, $"PortalName.Clean: returns '{text}'");
        }

        return text;
    }

    /// <summary>Do two portals have the same name? Big and small letters and outer spaces do not matter.</summary>
    internal static bool Same(string a, string b)
    {
        bool same = string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
        if (RuleLog.IsOn())
        {
            RuleLog.Every("PortalName.Same", RuleLog.StatusSeconds, $"PortalName.Same: returns {same} ('{a}', '{b}')");
        }

        return same;
    }
}
