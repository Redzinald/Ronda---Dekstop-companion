using Core.Animation;
using Core.Rope;

namespace Tests.Rope;

public class RopeLineTests
{
    private static readonly TimeSpan Refresh = TimeSpan.FromMilliseconds(16);
    private readonly RopeLine _rope = new(34);

    [Fact]
    public void HangsBetweenHisMouthAndYourHand()
    {
        SpritePoint mouth = new(100, 60);
        SpritePoint hand = new(80, 60);
        _rope.Lay(mouth, hand);
        Run(100, mouth, hand);

        Assert.Equal(mouth, _rope.Points[0]);
        Assert.Equal(hand, _rope.Points[^1]);
        Assert.True(_rope.Points[5].Y > 65);
        Assert.InRange(Length(), 33, 36);
    }

    [Theory]
    [InlineData(120)]
    [InlineData(-120)]
    public void BouncesOffTheSideWalls(double across)
    {
        _rope.Walls = new RopeWalls(40, 160, -200);
        _rope.Throw(100, across, 55);

        double farthest = 0;
        for (int each = 0; each < 150; each++)
        {
            Run(1, null, null);
            Assert.All(_rope.Points, point => Assert.InRange(point.X, 40, 160));
            farthest = Math.Max(farthest, Math.Abs(_rope.MiddleX - 100));
        }

        Assert.True(farthest > 35);
        Assert.True(Math.Abs(_rope.MiddleX - 100) < farthest - 5);
    }

    [Fact]
    public void BouncesOffTheCeiling()
    {
        _rope.Walls = new RopeWalls(0, 400, 20);
        _rope.Throw(100, 60, 300);

        for (int each = 0; each < 150; each++)
        {
            Run(1, null, null);
            Assert.All(_rope.Points, point => Assert.InRange(point.Y, 20, 89));
        }

        Assert.True(_rope.TouchesFloor);
    }

    [Fact]
    public void FallsAndLiesFlatOnTheFloorWhenLetGo()
    {
        SpritePoint hand = new(80, -400);
        _rope.Lay(new SpritePoint(80, -366), hand);
        Run(100, null, hand);
        Assert.False(_rope.TouchesFloor);

        _rope.Loosen();
        Run(150, null, null);

        Assert.All(_rope.Points, point => Assert.InRange(point.Y, 80, 89));
        Assert.InRange(_rope.MiddleX, 60, 100);
    }

    [Theory]
    [InlineData(120)]
    [InlineData(-120)]
    public void FliesUpAndOutThenLiesOnTheFloor(double across)
    {
        _rope.Throw(500, across, 55);
        double top = double.MaxValue;
        for (int each = 0; each < 30; each++)
        {
            Run(1, null, null);
            top = Math.Min(top, _rope.MiddleRow);
        }

        Assert.InRange(top, 89 - 57, 89 - 53);
        Assert.False(_rope.TouchesFloor);

        Run(100, null, null);
        Assert.True(_rope.TouchesFloor);
        Assert.InRange(_rope.MiddleX - 500 - across, -15, 15);
    }

    private double Length()
    {
        return _rope.Points.Zip(_rope.Points.Skip(1), (a, b) => double.Hypot(a.X - b.X, a.Y - b.Y)).Sum();
    }

    private void Run(int refreshes, SpritePoint? mouth, SpritePoint? hand)
    {
        for (int each = 0; each < refreshes; each++)
        {
            _rope.Advance(Refresh, mouth, hand);
        }
    }
}
