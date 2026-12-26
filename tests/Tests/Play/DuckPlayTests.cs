using Core.Pet;
using Core.Play;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Play;

public class DuckPlayTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly RondaSettings _settings = new();
    private readonly PetStateMachine _pet = new();
    private readonly DuckPlay _play;

    public DuckPlayTests()
    {
        _play = new DuckPlay(_pet, _time, _settings);
        _pet.Handle(PetEvent.DuckPlayStarted);
        _play.Start();
    }

    [Fact]
    public void IsOverAfterTwentySecondsAlone()
    {
        Wait(19.5);
        Assert.False(_play.IsOver);

        Wait(0.5);
        Assert.True(_play.IsOver);
    }

    [Fact]
    public void TouchingTheDuckStartsTheTimeOver()
    {
        Wait(15);
        _play.Touch();

        Wait(19.5);
        Assert.False(_play.IsOver);

        Wait(0.5);
        Assert.True(_play.IsOver);
    }

    [Fact]
    public void DoesNotCountWhileYouHoldTheDuck()
    {
        Wait(15);
        _play.IsHeld = true;
        Wait(60);
        Assert.False(_play.IsOver);

        _play.IsHeld = false;
        Wait(19.5);
        Assert.False(_play.IsOver);

        Wait(0.5);
        Assert.True(_play.IsOver);
    }

    [Fact]
    public void CountsOnlyWhileHePlaysWithTheDuck()
    {
        Wait(15);
        _pet.Handle(PetEvent.DragStarted);

        Wait(60);

        Assert.False(_play.IsOver);
    }

    [Fact]
    public void ANewGameStartsTheTimeOver()
    {
        Wait(20);

        _play.Start();

        Assert.False(_play.IsOver);
    }

    private void Wait(double seconds)
    {
        TimeSpan step = TimeSpan.FromSeconds(0.25);
        for (TimeSpan waited = TimeSpan.Zero; waited < TimeSpan.FromSeconds(seconds); waited += step)
        {
            _time.Advance(step);
            _play.Step();
        }
    }
}
