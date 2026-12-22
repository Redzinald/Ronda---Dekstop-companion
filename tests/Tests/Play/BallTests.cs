using Core.Ground;
using Core.Pet;
using Core.Play;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Play;

public class BallTests
{
    private static readonly SpaceWithoutTaskbar WorkArea = new(0, 0, 1920, 1032);
    private static readonly SpaceWithoutTaskbar LeftMonitor = new(-1920, 0, 1920, 1032);
    private const double Scale = 2;
    private const int Floor = 1032 - 18;
    private const int RightWall = 1920 - 18;
    private static readonly TimeSpan Millisecond = TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16);

    private readonly FakeTimeProvider _time = new();
    private readonly RondaSettings _settings = new();

    [Fact]
    public void IsNotOutUntilThrown()
    {
        Ball ball = new(_time, _settings);

        Assert.False(ball.IsOut);
        Assert.False(ball.IsMoving);
    }

    [Fact]
    public void StartsWhereItIsThrownFrom()
    {
        Ball ball = new(_time, _settings);
        int thrown = 0;
        ball.Thrown += () => thrown++;

        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);

        Assert.Equal(new Coordinates(900, Floor), ball.Position);
        Assert.True(ball.IsOut);
        Assert.True(ball.IsMoving);
        Assert.Equal(1, thrown);
    }

    [Fact]
    public void FliesAbout110PxHighAndFirstLandsAbout340PxAway()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);

        List<Coordinates> path = Fly(ball, TimeSpan.FromSeconds(1), Millisecond);
        Coordinates firstLanding = path.SkipWhile(point => point.Y == Floor).First(point => point.Y == Floor);

        Assert.InRange(Floor - path.Min(point => point.Y), 108, 112);
        Assert.InRange(firstLanding.X - 900, 336, 344);
    }

    [Fact]
    public void FliesLeftWhenThrownLeft()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), Facing.Left, WorkArea, Scale);

        Coordinates position = Fly(ball, TimeSpan.FromMilliseconds(100), Frame)[^1];

        Assert.True(position.X < 900);
        Assert.True(position.Y < Floor);
    }

    [Fact]
    public void EachBounceIsLowerThanTheOneBefore()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);

        List<int> heights = HopHeights(Fly(ball, TimeSpan.FromSeconds(3), Millisecond));

        Assert.True(heights.Count >= 3);
        Assert.All(heights.Zip(heights.Skip(1)), pair => Assert.True(pair.Second < pair.First));
    }

    [Fact]
    public void RollsToAStopOnTheFloor()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);

        Coordinates stopped = Fly(ball, TimeSpan.FromSeconds(5), Frame)[^1];
        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.False(ball.IsMoving);
        Assert.True(ball.IsOut);
        Assert.Equal(Floor, stopped.Y);
        Assert.True(stopped.X > 900 + 340);
        Assert.Equal(stopped, ball.Step([WorkArea]));
    }

    [Fact]
    public void BouncesOffTheScreenEdgeAndNeverLeavesIt()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(1800, Floor), Facing.Right, WorkArea, Scale);

        List<Coordinates> path = Fly(ball, TimeSpan.FromSeconds(5), Millisecond);

        Assert.All(path, point =>
        {
            Assert.InRange(point.X, 0, RightWall);
            Assert.InRange(point.Y, 0, Floor);
        });
        Assert.Contains(path, point => point.X == RightWall);
        Assert.True(path[^1].X < RightWall);
        Assert.False(ball.IsMoving);
    }

    [Fact]
    public void BouncesOffTheTopOfTheScreen()
    {
        Ball ball = new(_time, _settings with { BallThrowHeight = 1000 });
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);

        List<Coordinates> path = Fly(ball, TimeSpan.FromSeconds(1), Millisecond);

        Assert.All(path, point => Assert.True(point.Y >= 0));
        Assert.Contains(path, point => point.Y == 0);
    }

    [Fact]
    public void GoesOnToTheMonitorBeyondTheEdge()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(200, Floor), Facing.Left, WorkArea, Scale);

        List<Coordinates> path = Fly(ball, TimeSpan.FromSeconds(5), Frame, WorkArea, LeftMonitor);

        Assert.False(ball.IsMoving);
        Assert.InRange(path[^1].X, LeftMonitor.X, -18);
        Assert.Equal(Floor, path[^1].Y);
    }

    [Fact]
    public void FallsToTheLowerFloorOfTheMonitorBeyond()
    {
        SpaceWithoutTaskbar withoutTaskbar = new(-1920, 0, 1920, 1080);
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(200, Floor), Facing.Left, WorkArea, Scale);

        Coordinates stopped = Fly(ball, TimeSpan.FromSeconds(5), Frame, WorkArea, withoutTaskbar)[^1];

        Assert.True(stopped.X < 0);
        Assert.Equal(1080 - 18, stopped.Y);
    }

    [Fact]
    public void BouncesBackWhereThereIsNoMonitorBeyond()
    {
        SpaceWithoutTaskbar rightMonitor = new(1920, 0, 1920, 1032);
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(200, Floor), Facing.Left, WorkArea, Scale);

        List<Coordinates> path = Fly(ball, TimeSpan.FromSeconds(5), Frame, WorkArea, rightMonitor);

        Assert.All(path, point => Assert.InRange(point.X, 0, RightWall));
    }

    [Fact]
    public void RollsBackWhenTheMonitorBeyondEndsAboveItsFloor()
    {
        SpaceWithoutTaskbar shorter = new(-1920, 0, 1920, 1000);
        Ball ball = new(_time, _settings with { BallThrowHeight = 1 });
        ball.Throw(new Coordinates(200, Floor), Facing.Left, WorkArea, Scale);

        List<Coordinates> path = Fly(ball, TimeSpan.FromSeconds(5), Frame, WorkArea, shorter);

        Assert.All(path, point => Assert.InRange(point.X, 0, RightWall));
    }

    [Fact]
    public void StartsInsideTheWorkAreaWhenThrownFromOutsideIt()
    {
        Ball ball = new(_time, _settings);

        ball.Throw(new Coordinates(1930, Floor + 40), Facing.Left, WorkArea, Scale);

        Assert.Equal(new Coordinates(RightWall, Floor), ball.Position);
    }

    [Fact]
    public void MovesTheSameAtAnyFrameRate()
    {
        FakeTimeProvider fastTime = new();
        FakeTimeProvider slowTime = new();
        Ball fast = new(fastTime, _settings);
        Ball slow = new(slowTime, _settings);
        fast.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        slow.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);

        for (int common = 0; common < 20; common++)
        {
            Coordinates fastPosition = StepEvery(fast, fastTime, TimeSpan.FromMilliseconds(7), 16);
            Coordinates slowPosition = StepEvery(slow, slowTime, TimeSpan.FromMilliseconds(16), 7);

            Assert.Equal(fastPosition, slowPosition);
        }
    }

    [Fact]
    public void ALongPauseMovesItNoFurtherThanTheLongestFrame()
    {
        FakeTimeProvider pausedTime = new();
        Ball paused = new(pausedTime, _settings);
        Ball smooth = new(_time, _settings);
        paused.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        smooth.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);

        pausedTime.Advance(TimeSpan.FromSeconds(2));
        _time.Advance(_settings.BallLongestFrame);

        Assert.Equal(smooth.Step([WorkArea]), paused.Step([WorkArea]));
    }

    [Fact]
    public void ThrowingAgainStartsOverFromTheNewSpot()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ = Fly(ball, TimeSpan.FromSeconds(5), Frame);

        ball.Throw(new Coordinates(500, Floor), Facing.Left, WorkArea, Scale);
        Coordinates position = Fly(ball, TimeSpan.FromMilliseconds(100), Frame)[^1];

        Assert.True(ball.IsMoving);
        Assert.True(position.X < 500);
    }

    private List<Coordinates> Fly(Ball ball, TimeSpan howLong, TimeSpan frame, params SpaceWithoutTaskbar[] monitors)
    {
        List<Coordinates> path = [];
        for (TimeSpan flown = TimeSpan.Zero; flown < howLong; flown += frame)
        {
            _time.Advance(frame);
            path.Add(ball.Step(monitors.Length > 0 ? monitors : [WorkArea]));
        }

        return path;
    }

    private static Coordinates StepEvery(Ball ball, FakeTimeProvider time, TimeSpan frame, int frames)
    {
        Coordinates position = ball.Position;
        for (int each = 0; each < frames; each++)
        {
            time.Advance(frame);
            position = ball.Step([WorkArea]);
        }

        return position;
    }

    private static List<int> HopHeights(List<Coordinates> path)
    {
        List<int> heights = [];
        int highest = Floor;
        foreach (Coordinates point in path)
        {
            highest = Math.Min(highest, point.Y);
            if (point.Y == Floor && highest < Floor)
            {
                heights.Add(Floor - highest);
                highest = Floor;
            }
        }

        return heights;
    }
}
