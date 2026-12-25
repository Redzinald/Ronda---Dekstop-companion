using Core.Animation;
using Core.Rope;
using Core.Settings;

namespace Tests.Rope;

public class TugRulesTests
{
    private static readonly SpritePoint Mouth = new(100, 62);
    private readonly TugRules _rules = new(new RondaSettings());

    [Theory]
    [InlineData(66, 62, 0, TugMode.Loop)]
    [InlineData(58, 62, 5, TugMode.Slide)]
    [InlineData(80, 62, 0, TugMode.Back)]
    [InlineData(100, 20, 0, TugMode.Loop)]
    [InlineData(100, 13, 0, TugMode.Rear)]
    [InlineData(100, -14, 0, TugMode.Rear)]
    [InlineData(100, -16, 0, TugMode.Hang)]
    [InlineData(-200, 25, 9, TugMode.Slide)]
    public void DoesWhatYourHandAsksFor(double handX, double handY, double pulledAcross, TugMode expected)
    {
        Assert.Equal(expected, Choose(handX, handY, pulledAcross: pulledAcross));
    }

    [Fact]
    public void HangsUntilHisFeetAreBackOnTheFloor()
    {
        Assert.Equal(TugMode.Hang, Choose(100, -5, TugMode.Hang));
        Assert.Equal(TugMode.Rear, Choose(100, 1, TugMode.Hang));
    }

    [Fact]
    public void ShakesTheRopeWhileItIsTaut()
    {
        Assert.Equal(TugMode.Shake, Choose(66, 62, isShaking: true));
        Assert.Equal(TugMode.Slide, Choose(50, 62, isShaking: true, pulledAcross: 9));
    }

    [Theory]
    [InlineData(TugMode.Loop, 72, TugMode.Loop)]
    [InlineData(TugMode.Back, 72, TugMode.Back)]
    [InlineData(TugMode.Back, 66, TugMode.Loop)]
    public void StepsBackUntilTheRopeIsTautAgain(TugMode now, double handX, TugMode expected)
    {
        Assert.Equal(expected, Choose(handX, 62, now));
    }

    [Fact]
    public void KeepsAtItForAFewFramesUnlessHeIsLifted()
    {
        Assert.Equal(TugMode.Back, Choose(50, 62, TugMode.Back, framesLeft: 1, pulledAcross: 9));
        Assert.Equal(TugMode.Slide, Choose(50, 62, TugMode.Back, framesLeft: 0, pulledAcross: 9));
        Assert.Equal(TugMode.Hang, Choose(100, -20, TugMode.Back, framesLeft: 1));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(8, 0.5)]
    [InlineData(60, 0.35)]
    public void GetsTiredButNeverGivesUp(double seconds, double strength)
    {
        Assert.Equal(strength, _rules.Strength(TimeSpan.FromSeconds(seconds)), 6);
    }

    private TugMode Choose(double handX, double handY, TugMode mode = TugMode.Loop, bool isShaking = false, int framesLeft = 0, double pulledAcross = 0)
    {
        return _rules.Choose(new TugMoment(new SpritePoint(handX, handY), Mouth, pulledAcross, isShaking, mode, framesLeft));
    }
}
