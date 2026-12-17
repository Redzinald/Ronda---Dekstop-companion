using Core.Animation;
using Core.Settings;

namespace Tests.Animation;

public class CubicBezierTests
{
    [Fact]
    public void StartsAtZeroAndEndsAtOne()
    {
        CubicBezier curve = new RondaSettings().MenuPopEasing;

        Assert.Equal(0, curve.Ease(0));
        Assert.Equal(1, curve.Ease(1));
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(0.5)]
    [InlineData(0.9)]
    public void AStraightCurveChangesNothing(double x)
    {
        Assert.Equal(x, new CubicBezier(0, 0, 1, 1).Ease(x), 6);
    }

    [Fact]
    public void MatchesTheBrowsersEaseCurve()
    {
        Assert.Equal(0.8024, new CubicBezier(0.25, 0.1, 0.25, 1).Ease(0.5), 4);
    }

    [Fact]
    public void ThePopCurveOvershootsALittle()
    {
        CubicBezier curve = new RondaSettings().MenuPopEasing;

        double highest = Enumerable.Range(0, 101).Max(step => curve.Ease(step / 100.0));

        Assert.InRange(highest, 1.05, 1.1);
    }
}
