using Core.Animation;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Rest;
using Core.Settings;
using Core.Snacks;
using Core.Stats;
using Core.Tricks;

using Microsoft.Extensions.Time.Testing;

using Tests.Attention;
using Tests.Hiding;
using Tests.Pet;
using Tests.Play;
using Tests.Snacks;

namespace Tests.Rest;

public class RestScene
{
    private readonly FetchScene _scene = new(ClipNames.CatchLow);
    private readonly Tiredness _tiredness;
    private readonly Performing _performing;

    public RestScene(double dreamChance = 0, bool zzz = true)
    {
        Settings = _scene.Settings with { DreamChance = dreamChance, SleepWithZzz = zzz };
        Idle = new FakeIdleMonitor(Time);
        LookAtYou = new LookAtYou(Menu, Pet, Player);
        _performing = new Performing(Pet, Player, FetchScene.Clips, new KnownTricks(new FakePetMemoryStore()));
        Resting = new Resting(Pet, Player, FetchScene.Clips, Menu, _performing, Idle, Meters, Time, Settings, new Random(1));
        FullscreenHiding hiding = new(new FullscreenFinder(new FakeForegroundApp(), Settings, Time), Pet, Menu);
        Biscuit biscuit = new(new FakeMouseCursor(500), Time, Settings);
        SnackStock stock = new(new FakePetMemoryStore());
        Snacking snacking = new(Pet, Player, FetchScene.Clips, _scene.Turning, new SnackAim(FetchScene.Clips), biscuit, stock, hiding, Time, Settings);
        SnackOffer offer = new(Pet, Player, _performing, snacking, stock, biscuit, hiding, new FakeRightClicks(), Time, Settings);
        _tiredness = new Tiredness(Meters, Pet, Player, _scene.Wandering, Resting, _scene.Fetch, Menu, snacking, offer);
    }

    public RondaSettings Settings { get; }

    public FakeTimeProvider Time => _scene.Time;

    public PetStateMachine Pet => _scene.Pet;

    public ClipPlayer Player => _scene.Player;

    public PetMenu Menu => _scene.Menu;

    public FakeIdleMonitor Idle { get; }

    public LookAtYou LookAtYou { get; }

    public Resting Resting { get; }

    public Meters Meters => _scene.Meters;

    public IEnumerable<string> RestClips => _scene.Started.Where(clip => clip is not (ClipNames.IdleLoop or ClipNames.IdleBlink));

    public TimeSpan Run(TimeSpan duration, bool userIsActive = false)
    {
        return RunUntil(() => false, duration, userIsActive);
    }

    public TimeSpan RunUntil(string clip, bool userIsActive = false)
    {
        TimeSpan took = RunUntil(() => Player.CurrentClip == clip, TimeSpan.FromHours(1), userIsActive);
        Assert.Equal(clip, Player.CurrentClip);
        return took;
    }

    public TimeSpan RunUntil(PetState state, bool userIsActive = false)
    {
        TimeSpan took = RunUntil(() => Pet.State == state, TimeSpan.FromHours(1), userIsActive);
        Assert.Equal(state, Pet.State);
        return took;
    }

    private TimeSpan RunUntil(Func<bool> done, TimeSpan atMost, bool userIsActive)
    {
        TimeSpan ran = TimeSpan.Zero;
        while (!done() && ran < atMost)
        {
            Time.Advance(Settings.TickInterval);
            ran += Settings.TickInterval;
            if (userIsActive)
            {
                Idle.Input();
            }

            Meters.Step();
            if (Player.Tick())
            {
                _performing.Step();
                Resting.Step();
                _tiredness.Step();
            }
        }

        return ran;
    }
}
