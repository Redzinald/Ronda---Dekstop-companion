using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Play;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Play;

public class BallPutAwayTests
{
    private static readonly SpaceWithoutTaskbar WorkArea = new(0, 0, 1920, 1032);
    private const double Scale = 2;
    private const int Floor = 1032 - 18;

    private readonly FakeTimeProvider _time = new();
    private readonly RondaSettings _settings = new();
    private readonly PetStateMachine _pet = new();
    private readonly Ball _ball;
    private readonly BallPutAway _putAway;

    public BallPutAwayTests()
    {
        _ball = new Ball(_time, _settings);
        _putAway = new BallPutAway(_ball, _pet, _time, _settings);
    }

    [Fact]
    public void DisappearsAfterLyingUntouchedForFifteenSeconds()
    {
        bool gone = false;
        _ball.Gone += () => gone = true;
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        WaitUntilItRests();

        Wait(TimeSpan.FromSeconds(14.8));
        Assert.True(_ball.IsOut);

        Wait(TimeSpan.FromSeconds(0.2));
        Assert.False(_ball.IsOut);
        Assert.True(gone);
        Assert.False(_ball.CatchesMouse(_ball.Position));
    }

    [Fact]
    public void StaysWhileHeChasesIt()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        WaitUntilItRests();
        _pet.Handle(PetEvent.ChaseStarted);

        Wait(TimeSpan.FromSeconds(20));

        Assert.True(_ball.IsOut);
    }

    [Fact]
    public void GrabbingItStartsTheFifteenSecondsAgain()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        WaitUntilItRests();
        Wait(TimeSpan.FromSeconds(10));

        _ball.Grab(_ball.Position);
        Wait(TimeSpan.FromSeconds(1));
        _ball.Release();
        WaitUntilItRests();
        Wait(TimeSpan.FromSeconds(10));

        Assert.True(_ball.IsOut);
    }

    [Fact]
    public void ANewThrowBringsItBack()
    {
        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        WaitUntilItRests();
        Wait(TimeSpan.FromSeconds(16));

        _ball.Throw(new Coordinates(900, Floor), Facing.Right, WorkArea, Scale);
        Wait(TimeSpan.FromSeconds(1));

        Assert.True(_ball.IsOut);
    }

    [Fact]
    public void IsPutAwayFifteenSecondsAfterHeDropsIt()
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Play.Request();
        scene.FramesUntil(() => scene.Ball.IsWithRonda);
        scene.FramesUntil(() => !scene.Ball.IsWithRonda && scene.Pet.State == PetState.Idle);
        DateTimeOffset dropped = scene.Time.GetUtcNow();

        scene.FramesUntil(() => !scene.Ball.IsOut);

        Assert.InRange(scene.Time.GetUtcNow() - dropped, TimeSpan.FromSeconds(14.8), TimeSpan.FromSeconds(15.2));
    }

    private void WaitUntilItRests()
    {
        do
        {
            Tick();
        }
        while (_ball.IsMoving);
    }

    private void Wait(TimeSpan howLong)
    {
        for (TimeSpan waited = TimeSpan.Zero; waited < howLong; waited += _settings.TickInterval)
        {
            Tick();
        }
    }

    private void Tick()
    {
        _time.Advance(_settings.TickInterval);
        _ = _ball.Step([WorkArea]);
        _putAway.Step();
    }
}
