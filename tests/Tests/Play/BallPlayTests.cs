using Core.Animation;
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
    private static readonly TimeSpan Never = TimeSpan.FromHours(1);
    private static readonly ClipCatalog Clips = ClipCatalog.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Animation", "ronda_anim.json")));
    private const int StandingTop = 1032 - 186;
    private const int BallOnTheFloor = 1032 - 18;

    private readonly FakeTimeProvider _time = new();
    private readonly PetStateMachine _pet = new();
    private readonly RondaSettings _settings = ThrowingFor(ClipNames.CatchLow);
    private readonly Ball _ball;
    private readonly Turning _turning;
    private readonly ClipPlayer _player;

    public BallPlayTests()
    {
        _ball = new Ball(_time, _settings);
        _turning = new Turning(_settings);
        _player = new ClipPlayer(Clips, _settings, new Random(1));
    }

    private static RondaSettings ThrowingFor(string catchClip)
    {
        return new RondaSettings
        {
            BallThrowWeights = new Dictionary<string, int> { [catchClip] = 1 },
            AimedStrideMin = 1,
            AimedStrideMax = 1,
            BlinkEveryMin = Never,
            BlinkEveryMax = Never,
            FidgetEveryMin = Never,
            FidgetEveryMax = Never,
        };
    }

    private BallPlay Play(string catchClip = ClipNames.CatchLow)
    {
        RondaSettings settings = ThrowingFor(catchClip);
        return new BallPlay(_ball, _turning, _pet, _player, new CatchPlanner(Clips, settings), new FetchScene(ClipNames.CatchLow).Meters, settings, new Random(1));
    }

    private Coordinates FlyFor(TimeSpan howLong)
    {
        TimeSpan frame = TimeSpan.FromMilliseconds(12.5);
        for (TimeSpan flown = TimeSpan.Zero; flown < howLong; flown += frame)
        {
            _time.Advance(frame);
            _ = _ball.Step([WorkArea]);
        }

        return _ball.Center;
    }

    [Fact]
    public void ThrowsNothingUntilAsked()
    {
        Play().Step(new Coordinates(900, StandingTop), WorkArea, Window);

        Assert.False(_ball.IsOut);
    }

    [Theory]
    [InlineData(100, Facing.Right, 100 + 142)]
    [InlineData(1600, Facing.Left, 1600 + 32)]
    public void TurnsToTheSideWithMoreRoomAndThrowsFromInFrontOfHisFrontPaws(int dogX, Facing toward, int ballX)
    {
        BallPlay play = Play();

        play.Request();
        play.Step(new Coordinates(dogX, StandingTop), WorkArea, Window);

        Assert.True(_ball.IsOut);
        Assert.Equal(toward, _turning.Facing);
        Assert.Equal(new Coordinates(ballX, BallOnTheFloor), _ball.Position);
    }

    [Theory]
    [InlineData(100, 1)]
    [InlineData(1600, -1)]
    public void ThrowsTowardTheSideWithMoreRoom(int dogX, int direction)
    {
        BallPlay play = Play();
        play.Request();
        play.Step(new Coordinates(dogX, StandingTop), WorkArea, Window);
        int startX = _ball.Position.X;

        _time.Advance(TimeSpan.FromMilliseconds(50));
        int movedBy = _ball.Step([WorkArea]).X - startX;

        Assert.Equal(direction, Math.Sign(movedBy));
    }

    [Fact]
    public void WaitsUntilHeStandsIdle()
    {
        BallPlay play = Play();
        _player.Play(ClipNames.LookBack, ClipNames.IdleLoop);

        play.Request();
        play.Step(new Coordinates(900, StandingTop), WorkArea, Window);
        Assert.False(_ball.IsOut);

        while (_player.CurrentClip != ClipNames.IdleLoop)
        {
            _player.Tick();
        }

        play.Step(new Coordinates(900, StandingTop), WorkArea, Window);
        Assert.True(_ball.IsOut);
    }

    [Fact]
    public void WaitsWhileHeIsBusy()
    {
        BallPlay play = Play();
        _pet.Handle(PetEvent.ChaseStarted);

        play.Request();
        play.Step(new Coordinates(900, StandingTop), WorkArea, Window);

        Assert.False(_ball.IsOut);
    }

    [Fact]
    public void ThrowsOncePerPress()
    {
        BallPlay play = Play();
        int thrown = 0;
        _ball.Launched += () => thrown++;

        play.Request();
        play.Step(new Coordinates(900, StandingTop), WorkArea, Window);
        play.Step(new Coordinates(900, StandingTop), WorkArea, Window);

        Assert.Equal(1, thrown);
    }

    [Theory]
    [InlineData(ClipNames.CatchHigh)]
    [InlineData(ClipNames.CatchMid)]
    public void AimsHighAndHeadHeightThrowsAtWhereHisMouthWillBeOnTheCatchFrame(string catchClip)
    {
        BallPlay play = Play(catchClip);
        Coordinates dog = new(500, StandingTop);
        CatchAim aim = new CatchPlanner(Clips, _settings).AimFor(catchClip, dog, Facing.Right, 1, Window, WorkArea)!;

        play.Request();
        play.Step(dog, WorkArea, Window);
        Coordinates there = FlyFor(aim.In);

        Assert.InRange(there.X - aim.Target.X, -1.5, 1.5);
        Assert.InRange(there.Y - aim.Target.Y, -1.5, 1.5);
    }

    [Fact]
    public void ThrowsAHighBallSomewhatNearerOrFartherEachTime()
    {
        RondaSettings settings = new() { BallThrowWeights = new Dictionary<string, int> { [ClipNames.CatchHigh] = 1 } };
        BallPlay play = new(_ball, _turning, _pet, _player, new CatchPlanner(Clips, settings), new FetchScene(ClipNames.CatchLow).Meters, settings, new Random(1));
        HashSet<int> distances = [];

        for (int throwing = 0; throwing < 3; throwing++)
        {
            play.Request();
            play.Step(new Coordinates(300, StandingTop), WorkArea, Window);
            distances.Add(FlyFor(TimeSpan.FromMilliseconds(500)).X);
        }

        Assert.Equal(3, distances.Count);
    }

    [Fact]
    public void ThrowsTheOrdinaryWayWhenThereIsNoRoomToRunForTheCatch()
    {
        SpaceWithoutTaskbar narrow = new(0, 0, 600, 1032);
        BallPlay play = Play(ClipNames.CatchHigh);

        play.Request();
        play.Step(new Coordinates(150, StandingTop), narrow, Window);
        int highest = BallOnTheFloor;
        for (int frame = 0; frame < 100; frame++)
        {
            _time.Advance(TimeSpan.FromMilliseconds(10));
            highest = Math.Min(highest, _ball.Step([narrow]).Y);
        }

        Assert.InRange(BallOnTheFloor - highest, 108, 112);
    }
}
