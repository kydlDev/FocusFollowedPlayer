// ColorHexTests.cs - ColorHex: the text of the F1 colour editor ("#RRGGBB" in, "#RRGGBB" out; wrong text is ...

namespace FocusFollowedPlayer.Tests.Unit;

/// <summary>ColorHex: the text of the F1 colour editor ("#RRGGBB" in, "#RRGGBB" out; wrong text is refused).</summary>
public class ColorHexTests
{
    [TestCase(0, 0, 0, "#000000")]
    [TestCase(255, 255, 255, "#FFFFFF")]
    [TestCase(0, 255, 255, "#00FFFF")]
    [TestCase(255, 128, 0, "#FF8000")]
    [TestCase(1, 2, 10, "#01020A")]
    public void Format_WritesUpperCaseHex(int r, int g, int b, string expected)
    {
        Assert.That(ColorHex.Format(r, g, b), Is.EqualTo(expected));
    }

    [Test]
    public void Format_ClampsEachChannel()
    {
        Assert.That(ColorHex.Format(-5, 300, 255), Is.EqualTo("#00FFFF"));
    }

    [TestCase("#00FFFF", 0, 255, 255)]
    [TestCase("00ffff", 0, 255, 255)]
    [TestCase("  #FF8000 ", 255, 128, 0)]
    [TestCase("#0a0B0c", 10, 11, 12)]
    public void TryParse_ReadsHexWithOrWithoutHash(string text, int er, int eg, int eb)
    {
        int r;
        int g;
        int b;

        Assert.That(ColorHex.TryParse(text, out r, out g, out b), Is.True);
        Assert.That(new[] { r, g, b }, Is.EqualTo(new[] { er, eg, eb }));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("#")]
    [TestCase("#12")]
    [TestCase("#1234567")]
    [TestCase("#GGGGGG")]
    [TestCase("#12 456")]
    [TestCase("#-12345")]
    public void TryParse_RefusesEverythingElse(string text)
    {
        int r;
        int g;
        int b;

        Assert.That(ColorHex.TryParse(text, out r, out g, out b), Is.False);
        Assert.That(r + g + b, Is.EqualTo(0));
    }

    [Test]
    public void RoundTrip_FormatThenParse_GivesTheSameChannels()
    {
        for (int v = 0; v < 256; v += 17)
        {
            int r;
            int g;
            int b;

            Assert.That(ColorHex.TryParse(ColorHex.Format(v, 255 - v, v / 2), out r, out g, out b), Is.True);
            Assert.That(new[] { r, g, b }, Is.EqualTo(new[] { v, 255 - v, v / 2 }));
        }
    }
}
