using Core.Animation;
using Core.Attention;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Settings;
using Core.Stats;

using Tests.Hiding;
using Tests.Play;
using Tests.Rest;
using Tests.Settings;

namespace Tests.Attention;

public class ComingScene
{
    private readonly FetchScene _scene;
    private readonly ComingToYou _coming;
    private readonly FakeForegroundApp _foreground = new();
    private readonly FullscreenHiding _hiding;
    private readonly CurrentUserSettings _user = new(new FakeSettingsStore(new UserSettings { WalksAround = true }));

    public ComingScene(int cursorX, double mood = 10, double energy = 100, int dogX = 500, bool walksAround = true)
    {
        _scene = new FetchScene(ClipNames.CatchLow, dogX, walksAround: false);
        _user.Change(_user.Value with { WalksAround = walksAround });
        Cursor = new FakeMouseCursor(cursorX);
        Idle = new FakeIdleMonitor(_scene.Time);
        _hiding = new FullscreenHiding(new FullscreenFinder(_foreground, _scene.Settings, _scene.Time), Pet, Menu);
        WalkToSpot walks = new(FetchScene.Clips, _scene.Turning);
        _coming = new ComingToYou(Pet, Player, walks, _scene.Wandering, new LookAtYou(Menu, Pet, Player), Menu, _hiding, _scene.Fetch, _scene.Ball, Meters, Idle, Cursor, _user, _scene.Settings);
        Meters.SetForDebugging(energy, mood);
    }

    public FakeMouseCursor Cursor { get; }

    public FakeIdleMonitor Idle { get; }

    public RondaSettings Settings => _scene.Settings;

    public PetStateMachine Pet => _scene.Pet;

    public ClipPlayer Player => _scene.Player;

    public PetMenu Menu => _scene.Menu;

    public Meters Meters => _scene.Meters;

    public Core.Play.Ball Ball => _scene.Ball;

    public bool StepsAreHeard => _coming.StepsAreHeard;

    public bool HasReachedYou => _coming.HasReachedYou;

    public int CenterX => FetchScene.Window.CenterOf(_scene.Position).X;

    public int LeftX => _scene.Position.X;

    public bool IsLooking => Player.CurrentClip is ClipNames.LookTurn or ClipNames.LookLoop or ClipNames.LookBlink;

    public int Looks => _scene.Started.Count(clip => clip == ClipNames.LookTurn);

    public int Walks => _scene.Started.Count(clip => clip == ClipNames.StartWalk);

    public void Hide()
    {
        _foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        _hiding.Check(new Coordinates(900, 900));
    }

    public TimeSpan Run(TimeSpan atMost, Func<bool>? until = null, bool userIsActive = true)
    {
        DateTimeOffset start = _scene.Time.GetUtcNow();
        while (_scene.Time.GetUtcNow() - start < atMost && until?.Invoke() != true)
        {
            if (userIsActive)
            {
                Idle.Input();
            }

            _scene.Frames(1);
            _coming.Step(_scene.Position, FetchScene.WorkArea, FetchScene.Window);
        }

        return _scene.Time.GetUtcNow() - start;
    }

    public TimeSpan RunUntil(Func<bool> done)
    {
        TimeSpan took = Run(TimeSpan.FromMinutes(15), done);
        Assert.True(done(), "it never happened");
        return took;
    }
}
