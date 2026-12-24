using Core.Animation;
using Core.Snacks;

using Tests.Play;

namespace Tests.Snacks;

public class SnackAimTests
{
    private readonly SnackAim _aim = new(FetchScene.Clips);

    [Theory]
    [InlineData(-100, 40, 3)]
    [InlineData(-60, 120, 0)]
    [InlineData(-20, 50, 3)]
    [InlineData(20, 80, 0)]
    [InlineData(12, 41, 6)]
    [InlineData(10, 10, 8)]
    [InlineData(22, -40, 8)]
    [InlineData(60, 20, 8)]
    [InlineData(60, 92, 8)]
    public void PicksTheSameStripAsTheArtScript(double x, double y, int strip)
    {
        Assert.Equal(strip, _aim.StripFor(new SpritePoint(x, y)));
    }

    [Fact]
    public void ABiscuitInHisMouthIsInTheMouthOfTheStripItPicks()
    {
        for (int strip = 0; strip < SnackClips.Strips; strip++)
        {
            SpritePoint mouth = _aim.TakePoint(strip);

            Assert.Equal(strip, _aim.StripFor(mouth));
            Assert.Equal(0, _aim.DistanceToMouth(strip, mouth));
        }
    }
}
