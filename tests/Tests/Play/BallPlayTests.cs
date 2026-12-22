using Core.Ground;
using Core.Pet;
using Core.Play;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Play;

public class BallPlayTests
{
    private static readonly SpaceWithoutTaskbar WorkArea = new(0, 0, 1920, 1032);
    private static readonly DogWindowDimensions Window = new(192, 192);
    private const int StandingTop = 1032 - 186;
    private const int BallOnTheFloor = 1032 - 18;

    private readonly FakeTimeProvider _time = new();
    private readonly Ball _ball;
    private readonly Turning _turning;
    private readonly BallPlay _play;

    public BallPlayTests()
    {
        RondaSettings settings = new();
        _ball = new Ball(_time, settings);
        _turning = new Turning(settings);
        _play = new BallPlay(_ball, _turning);
    }

    [Fact]
    public void ThrowsNothingUntilAsked()
    {
        _play.Step(new Coordinates(900, StandingTop), WorkArea, Window);

        Assert.False(_ball.IsOut);
    }

    [Fact]
    public void ThrowsFromInFrontOfHisFrontPawsWhenHeFacesLeft()
    {
        _play.Request();
        _play.Step(new Coordinates(900, StandingTop), WorkArea, Window);

        Assert.True(_ball.IsOut);
        Assert.Equal(new Coordinates(900 + 32, BallOnTheFloor), _ball.Position);
    }

    [Fact]
    public void ThrowsFromInFrontOfHisFrontPawsWhenHeFacesRight()
    {
        _turning.Face(Facing.Right);

        _play.Request();
        _play.Step(new Coordinates(900, StandingTop), WorkArea, Window);

        Assert.Equal(new Coordinates(900 + 142, BallOnTheFloor), _ball.Position);
    }

    [Theory]
    [InlineData(100, 1)]
    [InlineData(1600, -1)]
    public void ThrowsTowardTheSideWithMoreRoom(int dogX, int direction)
    {
        _play.Request();
        _play.Step(new Coordinates(dogX, StandingTop), WorkArea, Window);
        int startX = _ball.Position.X;

        _time.Advance(TimeSpan.FromMilliseconds(50));
        int movedBy = _ball.Step([WorkArea]).X - startX;

        Assert.Equal(direction, Math.Sign(movedBy));
    }

    [Fact]
    public void ThrowsOncePerPress()
    {
        int thrown = 0;
        _ball.Thrown += () => thrown++;

        _play.Request();
        _play.Step(new Coordinates(900, StandingTop), WorkArea, Window);
        _play.Step(new Coordinates(900, StandingTop), WorkArea, Window);

        Assert.Equal(1, thrown);
    }
}
