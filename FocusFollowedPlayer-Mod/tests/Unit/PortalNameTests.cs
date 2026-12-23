// PortalNameTests.cs - Portal names from other players: no tags, no control characters, never too long

using FocusFollowedPlayer.Features.Notifications.Domain;
using FsCheck;

namespace FocusFollowedPlayer.Tests.Unit;

/// <summary>Portal names from other players: no tags, no control characters, never too long.</summary>
[TestFixture]
public class PortalNameTests
{
    [TestCase(null, "")]
    [TestCase("", "")]
    [TestCase("  Home  ", "Home")]
    [TestCase("<color=red>Swamp</color>", "Swamp")]
    [TestCase("Line\nbreak\t", "Linebreak")]
    [TestCase("a < b", "a < b")]
    [TestCase("<size=400>", "")]
    public void Clean_ShowsOnlyTheName(string raw, string shown)
    {
        Assert.That(PortalName.Clean(raw), Is.EqualTo(shown));
    }

    [Test]
    public void Clean_CutsAtTheLimit_AndLeavesNoSpaceAtTheEnd()
    {
        string cut = PortalName.Clean(new string('a', PortalName.MaxLength - 1) + " b");
        using (Assert.EnterMultipleScope())
        {
            Assert.That(PortalName.Clean(new string('x', PortalName.MaxLength)),
                Has.Length.EqualTo(PortalName.MaxLength));
            Assert.That(PortalName.Clean(new string('x', PortalName.MaxLength + 1)),
                Has.Length.EqualTo(PortalName.MaxLength));
            Assert.That(cut, Is.EqualTo(new string('a', PortalName.MaxLength - 1)));
        }
    }

    [Test]
    public void Clean_ReadsOnlyTheFirst256Characters()
    {
        string raw = "<" + new string('c', 254) + ">" + "Name";
        using (Assert.EnterMultipleScope())
        {
            Assert.That(PortalName.Clean(raw), Is.Empty, "the name starts at character 257");
            Assert.That(PortalName.Clean("<" + new string('c', 253) + ">" + "Name"), Is.EqualTo("N"));
        }
    }

    [Test]
    public void Clean_IsAlwaysShort_AndWithoutTagsOrControlCharacters()
    {
        Props.Check(Prop.ForAll(Props.TextFrom("ab <>/=\n\t\u0001", 300).ToArbitrary(), raw =>
        {
            string name = PortalName.Clean(raw);
            int open = name.IndexOf('<');
            bool noTag = open < 0 || name.IndexOf('>', open) < 0;
            bool noControl = name.IndexOfAny(new[] { '\n', '\t', '\u0001' }) < 0;
            bool stable = name == name.Trim() && PortalName.Clean(name) == name;
            return name.Length <= PortalName.MaxLength && noTag && noControl && stable;
        }));
    }

    [TestCase("Home", " home ", true)]
    [TestCase(null, "", true)]
    [TestCase("Home", "Home 2", false)]
    [TestCase("Home", null, false)]
    public void Same_IgnoresCaseAndOuterSpaces(string a, string b, bool same)
    {
        Assert.That(PortalName.Same(a, b), Is.EqualTo(same));
    }
}
