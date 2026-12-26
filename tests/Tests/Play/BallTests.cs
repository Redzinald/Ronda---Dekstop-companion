using Core.Ground;
using Core.Pet;
using Core.Play;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

using static Tests.Ground.FullHdMonitor;

namespace Tests.Play;

public class BallTests
{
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
        ball.Launched += () => thrown++;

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

    [Fact]
    public void KnowsWhereItWillBeAtEachFrameToCome()
    {
        Ball ball = new(_time, _settings);
        TimeSpan every = TimeSpan.FromMilliseconds(31.25);
        ball.Throw(new Coordinates(1500, Floor), Facing.Right, WorkArea, Scale);
        _ = Fly(ball, TimeSpan.FromMilliseconds(48), Frame);
        _time.Advance(TimeSpan.FromMilliseconds(5));

        IReadOnlyList<BallPoint> path = ball.Predict([WorkArea], every, 96);

        for (int i = 1; i < path.Count; i++)
        {
            _ = StepEvery(ball, _time, every / 4, 4);
            Coordinates center = ball.Center;
            Assert.InRange(center.X - path[i].X, -1, 1);
            Assert.InRange(center.Y - path[i].Y, -1, 1);
        }

        Assert.False(ball.IsMoving);
    }

    [Fact]
    public void AnAimedThrowIsWhereItWasAimedWhenItWasAimed()
    {
        Ball ball = new(_time, _settings);

        ball.ThrowTo(new Coordinates(900, Floor), new BallPoint(1400, 700), TimeSpan.FromSeconds(1.25), WorkArea, Scale);
        _ = Fly(ball, TimeSpan.FromSeconds(1.25), TimeSpan.FromMilliseconds(12.5));

        Assert.InRange(ball.Center.X, 1399, 1401);
        Assert.InRange(ball.Center.Y, 699, 701);
    }

    [Fact]
    public void StaysInHisMouthUntilHeLetsGo()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        int carried = 0;
        ball.Carried += () => carried++;

        ball.CarryAt(new BallPoint(1000, 900), WorkArea);
        _ = Fly(ball, TimeSpan.FromSeconds(1), Frame);

        Assert.True(ball.IsWithRonda);
        Assert.False(ball.IsMoving);
        Assert.Equal(new Coordinates(1000, 900), ball.Center);
        Assert.Equal(1, carried);

        ball.LetGo();

        Assert.False(ball.IsWithRonda);
        Assert.Equal(new Coordinates(1000, 900), ball.Center);
    }

    [Fact]
    public void FallsWhenHeDropsItWithoutCountingAsAThrow()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        ball.CarryAt(new BallPoint(1000, 900), WorkArea);
        int launched = 0;
        ball.Launched += () => launched++;

        ball.Drop();
        Coordinates landed = Fly(ball, TimeSpan.FromSeconds(2), Frame)[^1];

        Assert.False(ball.IsWithRonda);
        Assert.Equal(Floor, landed.Y);
        Assert.Equal(1, launched);
        Assert.Equal(1, ball.Throws);
    }

    [Fact]
    public void CountsThrowsAndFlings()
    {
        Ball ball = new(_time, _settings);

        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        ball.ThrowTo(new Coordinates(900, Floor), new BallPoint(1400, 700), TimeSpan.FromSeconds(1), WorkArea, Scale);
        ball.Grab(ball.Center);
        ball.Release();

        Assert.Equal(3, ball.Throws);
    }

    [Fact]
    public void GrabbingItTakesItOutOfHisMouth()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        ball.CarryAt(new BallPoint(1000, 900), WorkArea);

        ball.Grab(ball.Center);

        Assert.False(ball.IsWithRonda);
        Assert.True(ball.IsHeld);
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

    [Theory]
    [InlineData(Facing.Right)]
    [InlineData(Facing.Left)]
    public void RollsForwardGoingRightAndBackwardGoingLeft(Facing toward)
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), toward, WorkArea, Scale);
        List<int> turns = [];

        Assert.Equal(0, ball.RollPicture);
        while (ball.IsMoving)
        {
            int before = ball.RollPicture;
            _ = StepEvery(ball, _time, Millisecond, 1);
            if (ball.RollPicture != before)
            {
                turns.Add((ball.RollPicture - before + 8) % 8);
            }
        }

        double moved = Math.Abs(ball.Position.X - 900) / Scale;
        Assert.All(turns, turn => Assert.Equal(toward == Facing.Right ? 1 : 7, turn));
        Assert.InRange(turns.Count, (moved / 2.8) - 1, (moved / 2.8) + 1);
    }

    [Fact]
    public void KeepsItsRollPictureWhileHeldCarriedAndThrownAgain()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        while (ball.RollPicture != 3)
        {
            _ = StepEvery(ball, _time, Millisecond, 1);
        }

        ball.Grab(ball.Position);
        _ = ball.Hold(new Coordinates(300, 400), WorkArea);
        Assert.Equal(3, ball.RollPicture);

        ball.Release();
        ball.CarryAt(new BallPoint(1000, 900), WorkArea);
        Assert.Equal(3, ball.RollPicture);

        ball.Throw(new Coordinates(500, Floor), Facing.Left, WorkArea, Scale);
        Assert.Equal(3, ball.RollPicture);
    }

    [Fact]
    public void PredictingLeavesTheRollPictureAlone()
    {
        Ball ball = new(_time, _settings);
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ = Fly(ball, TimeSpan.FromMilliseconds(100), Frame);
        int before = ball.RollPicture;

        for (int count = 1; count < 20; count++)
        {
            _ = ball.Predict([WorkArea], Frame, count);
            Assert.Equal(before, ball.RollPicture);
        }
    }

    [Fact]
    public void TellsHowHardItLandsInSpritePixelsEachTimeSofterThanBefore()
    {
        Ball ball = new(_time, _settings);
        List<double> landings = [];
        ball.Landed += landings.Add;
        ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ = ball.Predict([WorkArea], Frame, 100);
        Assert.Empty(landings);

        _ = Fly(ball, TimeSpan.FromSeconds(5), Frame);

        double[] expected = [406, 244, 146, 88];
        Assert.Equal(expected.Length, landings.Count);
        Assert.All(landings.Zip(expected), pair => Assert.Equal(pair.Second, pair.First, 3.0));
    }
}
