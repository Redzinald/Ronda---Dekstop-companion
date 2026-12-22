using Core.Ground;
using Core.Pet;
using Core.Play;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Play;

public class BallGrabTests
{
    private static readonly SpaceWithoutTaskbar WorkArea = new(0, 0, 1920, 1032);
    private static readonly SpaceWithoutTaskbar LeftMonitor = new(-1920, 0, 1920, 1032);
    private const double Scale = 2;
    private const int Floor = 1032 - 18;
    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(10);

    private readonly FakeTimeProvider _time = new();
    private readonly RondaSettings _settings = new();
    private readonly Ball _ball;

    public BallGrabTests()
    {
        _ball = new Ball(_time, _settings);
    }

    [Fact]
    public void CatchesTheMouseOnlyOnTheBall()
    {
        Assert.False(_ball.CatchesMouse(new Coordinates(905, Floor + 5)));

        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);

        Assert.True(_ball.CatchesMouse(new Coordinates(900, Floor)));
        Assert.True(_ball.CatchesMouse(new Coordinates(917, Floor + 17)));
        Assert.False(_ball.CatchesMouse(new Coordinates(918, Floor + 5)));
        Assert.False(_ball.CatchesMouse(new Coordinates(905, Floor - 1)));
    }

    [Fact]
    public void CatchesTheMouseAnywhereWhileHeld()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ball.Grab(new Coordinates(905, Floor + 5));

        Assert.True(_ball.CatchesMouse(new Coordinates(100, 100)));
    }

    [Fact]
    public void CantBeGrabbedBeforeItIsThrown()
    {
        _ball.Grab(new Coordinates(905, 505));

        Assert.False(_ball.IsHeld);
    }

    [Fact]
    public void FollowsTheCursorFromWhereItWasGrabbed()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ball.Grab(new Coordinates(905, Floor + 5));

        Coordinates position = _ball.Hold(new Coordinates(1005, 505), WorkArea);

        Assert.True(_ball.IsHeld);
        Assert.Equal(new Coordinates(1000, 500), position);
    }

    [Fact]
    public void StopsFlyingWhileHeld()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _time.Advance(TimeSpan.FromMilliseconds(100));
        Coordinates grabbedAt = _ball.Step([WorkArea]);
        _ball.Grab(grabbedAt);

        _time.Advance(TimeSpan.FromMilliseconds(200));

        Assert.False(_ball.IsMoving);
        Assert.Equal(grabbedAt, _ball.Step([WorkArea]));
    }

    [Fact]
    public void CantBeHeldBelowTheFloorOrOffTheScreen()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ball.Grab(new Coordinates(900, Floor));

        Assert.Equal(new Coordinates(900, Floor), _ball.Hold(new Coordinates(900, 1080), WorkArea));
        Assert.Equal(new Coordinates(0, 500), _ball.Hold(new Coordinates(-5, 500), WorkArea));
    }

    [Fact]
    public void CanBeCarriedToAnotherMonitor()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ball.Grab(new Coordinates(900, Floor));

        Coordinates position = _ball.Hold(new Coordinates(-500, 300), LeftMonitor);

        Assert.Equal(new Coordinates(-500, 300), position);
    }

    [Fact]
    public void FallsStraightDownWhenLetGoWithoutMoving()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ball.Grab(new Coordinates(900, Floor));
        HoldStill(new Coordinates(1000, 500));

        _ball.Release();
        Coordinates landed = Fly(TimeSpan.FromSeconds(5));

        Assert.False(_ball.IsHeld);
        Assert.False(_ball.IsMoving);
        Assert.Equal(new Coordinates(1000, Floor), landed);
    }

    [Fact]
    public void FliesOnAtTheSpeedItWasLetGo()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ball.Grab(new Coordinates(900, Floor));
        Coordinates letGoAt = Swing(new Coordinates(800, 500), stepX: 10);

        _ball.Release();
        Coordinates position = Fly(TimeSpan.FromMilliseconds(100));

        Assert.InRange(position.X - letGoAt.X, 98, 102);
    }

    [Fact]
    public void IsLetGoNoFasterThanTheFastestFling()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ball.Grab(new Coordinates(900, Floor));
        Coordinates letGoAt = Swing(new Coordinates(100, 500), stepX: 100);

        _ball.Release();
        Coordinates position = Fly(TimeSpan.FromMilliseconds(100));

        double fastestIn100Ms = _settings.BallMaxFlingSpeed * Scale * 0.1;
        Assert.InRange(position.X - letGoAt.X, fastestIn100Ms - 2, fastestIn100Ms + 2);
    }

    [Fact]
    public void ThrowingFromTheMenuWhileHeldLetsGoWithoutAFling()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        _ball.Grab(new Coordinates(900, Floor));
        _ = Swing(new Coordinates(100, 500), stepX: 100);

        _ball.Throw(new Coordinates(900, Floor), Facing.Left, WorkArea, Scale);
        _ball.Release();
        _time.Advance(TimeSpan.FromMilliseconds(100));

        Assert.False(_ball.IsHeld);
        Assert.True(_ball.Step([WorkArea]).X < 900);
    }

    private void HoldStill(Coordinates at)
    {
        for (int frame = 0; frame < 10; frame++)
        {
            _time.Advance(Frame);
            _ = _ball.Hold(at, WorkArea);
        }
    }

    private Coordinates Swing(Coordinates start, int stepX)
    {
        Coordinates position = start;
        for (int frame = 0; frame < 10; frame++)
        {
            _time.Advance(Frame);
            position = _ball.Hold(start with { X = start.X + (stepX * frame) }, WorkArea);
        }

        return position;
    }

    private Coordinates Fly(TimeSpan howLong)
    {
        Coordinates position = _ball.Position;
        for (TimeSpan flown = TimeSpan.Zero; flown < howLong; flown += Frame)
        {
            _time.Advance(Frame);
            position = _ball.Step([WorkArea]);
        }

        return position;
    }
}
