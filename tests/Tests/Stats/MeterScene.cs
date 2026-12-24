using Core.Animation;
using Core.Feeding;
using Core.Hiding;
using Core.Pet;
using Core.Settings;
using Core.Stats;

using Microsoft.Extensions.Time.Testing;

using Tests.Hiding;
using Tests.Pet;
using Tests.Play;
using Tests.Rest;

namespace Tests.Stats;

public class MeterScene
{
    private readonly FetchScene _scene = new(ClipNames.CatchLow);
    private readonly FakeForegroundApp _foreground = new();
    private readonly FullscreenHiding _hiding;

    public MeterScene(double energy = 100, double mood = 100, double bond = 0, TimeSpan? sinceLastMeal = null)
    {
        Time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 24, 9, 0, 0, TimeSpan.Zero));
        Idle = new FakeIdleMonitor(Time);
        _hiding = new FullscreenHiding(new FullscreenFinder(_foreground, Settings, Time), Pet, _scene.Menu);
        Store = new FakePetMemoryStore(new PetMemory { LastMealAt = Time.GetUtcNow() - (sinceLastMeal ?? TimeSpan.Zero) });
        Open();
        Meters.SetForDebugging(energy, mood, bond);
    }

    public RondaSettings Settings { get; } = new();

    public FakeTimeProvider Time { get; }

    public FakeIdleMonitor Idle { get; }

    public FakePetMemoryStore Store { get; }

    public PetStateMachine Pet => _scene.Pet;

    public Hunger Hunger { get; private set; } = null!;

    public Meters Meters { get; private set; } = null!;

    public DogStats Stats => new CurrentStats(Meters, Hunger, Time, Settings).Value;

    public void Open()
    {
        Hunger = new Hunger(Store, Time, Settings);
        Meters = new Meters(Store, Hunger, Pet, Idle, _hiding, Time, Settings);
    }

    public void CloseFor(TimeSpan duration)
    {
        Meters.Save();
        Time.Advance(duration);
        Open();
    }

    public void PlayFullscreen()
    {
        _foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        _hiding.Check(new Coordinates(900, 900));
        Assert.True(_hiding.IsHidden);
    }

    public void Run(TimeSpan duration, bool userIsActive = true)
    {
        for (TimeSpan ran = TimeSpan.Zero; ran < duration; ran += Settings.MetersCheckInterval)
        {
            Time.Advance(Settings.MetersCheckInterval);
            if (userIsActive)
            {
                Idle.Input();
            }

            Meters.Step();
        }
    }
}
