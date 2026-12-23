using FocusFollowedPlayer;

namespace FocusFollowedPlayer.Tests.Unit;

/// <summary>RangeGate: inside / outside the range with a dead zone (5 % of the range, 1 - 5 m) so glow and arrow do not
/// flicker at the limit.</summary>
[TestFixture]
public class RangeGateTests
{
    [TestCase(100f, 100f, true)]
    [TestCase(100.01f, 100f, false)]
    [TestCase(0f, 100f, true)]
    public void FirstCall_IsAPlainComparison(float distance, float range, bool want)
    {
        var gate = new RangeGate();
        Assert.That(gate.Evaluate(distance, range), Is.EqualTo(want));
    }

    [Test]
    public void Inside_StaysInsideUntilPastTheMargin()
    {
        var gate = new RangeGate();
        gate.Evaluate(50f, 100f);                                  // inside; margin = 5 m
        using (Assert.EnterMultipleScope())
        {
            Assert.That(gate.Evaluate(100f, 100f), Is.True, "at the limit");
            Assert.That(gate.Evaluate(104.9f, 100f), Is.True, "inside the dead zone");
            Assert.That(gate.Evaluate(105f, 100f), Is.True, "exactly at range + margin stays inside");
            Assert.That(gate.Evaluate(105.1f, 100f), Is.False, "past the dead zone");
        }
    }

    [Test]
    public void Outside_StaysOutsideUntilBelowTheMargin()
    {
        var gate = new RangeGate();
        gate.Evaluate(200f, 100f);                                 // outside; margin = 5 m
        using (Assert.EnterMultipleScope())
        {
            Assert.That(gate.Evaluate(100f, 100f), Is.False, "at the limit, still outside");
            Assert.That(gate.Evaluate(95.1f, 100f), Is.False, "inside the dead zone");
            Assert.That(gate.Evaluate(95f, 100f), Is.True, "exactly at range - margin comes back in");
        }
    }

    [TestCase(10f, 1f)]      // 5 % = 0.5 m -> clamped up to 1 m
    [TestCase(60f, 3f)]      // 5 % = 3 m
    [TestCase(400f, 5f)]     // 5 % = 20 m -> clamped down to 5 m
    public void Margin_IsFivePercentClampedToOneToFiveMetres(float range, float margin)
    {
        var gate = new RangeGate();
        gate.Evaluate(range - 1f, range);                          // inside
        Assert.That(gate.Evaluate(range + margin - 0.01f, range), Is.True, "just inside the margin");
        Assert.That(gate.Evaluate(range + margin + 0.01f, range), Is.False, "just past the margin");
    }

    [Test]
    public void Reset_MakesTheNextCallAPlainComparisonAgain()
    {
        var gate = new RangeGate();
        gate.Evaluate(50f, 100f);                                  // inside
        Assert.That(gate.Evaluate(103f, 100f), Is.True, "dead zone keeps it inside");
        gate.Reset();
        Assert.That(gate.Evaluate(103f, 100f), Is.False, "after the reset 103 m is simply outside 100 m");
    }
}
