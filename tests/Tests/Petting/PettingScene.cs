using Core.Animation;
using Core.DragAndDrop;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Petting;
using Core.Play;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

using Tests.Hiding;
using Tests.Play;

namespace Tests.Petting;

public class PettingScene
{
    public static readonly Coordinates Away = new(100, 100);

    private readonly FetchScene _scene = new(ClipNames.CatchLow);
    private bool _tickNext;

    public PettingScene(IReadOnlyDictionary<PetKind, int>? weights = null, int seed = 1)
    {
        Settings = weights is null ? _scene.Settings : _scene.Settings with { PetKindWeights = weights };
        Hiding = new FullscreenHiding(new FullscreenFinder(Foreground, Settings, Time), Pet, Menu);
        Stroking = new Stroking(Pet, Player, FetchScene.Clips, Fetch, Ball, Time, Settings, new Random(seed));
        Cursor = new CursorPetting(Stroking, Pet, Menu, GrabAndDrop, Hiding, Turning, Time, Settings);
        Player.FrameStarted += (clip, frame) => Frames.Add((clip, frame, Pet.State));
    }

    public RondaSettings Settings { get; }

    public FakeTimeProvider Time => _scene.Time;

    public PetStateMachine Pet => _scene.Pet;

    public ClipPlayer Player => _scene.Player;

    public Turning Turning => _scene.Turning;

    public PetMenu Menu => _scene.Menu;

    public GrabAndDrop GrabAndDrop => _scene.GrabAndDrop;

    public Ball Ball => _scene.Ball;

    public Fetch Fetch => _scene.Fetch;

    public FakeForegroundApp Foreground { get; } = new();

    public FullscreenHiding Hiding { get; }

    public Stroking Stroking { get; }

    public CursorPetting Cursor { get; }

    public Coordinates Dog => _scene.Position;

    public static DogWindowDimensions Window => FetchScene.Window;

    public List<string> Started => _scene.Started;

    public List<(string Clip, int Frame, PetState State)> Frames { get; } = [];

    public TimeSpan Elapsed { get; private set; }

    public IEnumerable<string> PettingClips => Started.Where(clip => clip is not (ClipNames.IdleLoop or ClipNames.IdleBlink or ClipNames.LookBack));

    public void RequestAndStep()
    {
        Stroking.Request();
        Stroking.Step();
    }

    public void ThrowTheBall()
    {
        Ball.Throw(new Coordinates(Dog.X + 32, Dog.Y + 160), Facing.Left, FetchScene.WorkArea, Window.Scale);
    }

    public void LetTheBallComeToRest()
    {
        _scene.LetTheBallComeToRest();
    }

    public void FetchSeesTheThrow()
    {
        _ = Fetch.Step(Dog, FetchScene.WorkArea, [FetchScene.WorkArea], Window);
    }

    public void Run(TimeSpan duration, Func<TimeSpan, Coordinates>? cursor = null)
    {
        TimeSpan end = Elapsed + duration;
        while (Elapsed < end)
        {
            HalfTick(cursor);
        }
    }

    public void RunUntil(Func<bool> done, Func<TimeSpan, Coordinates>? cursor = null)
    {
        for (int i = 0; !done(); i++)
        {
            Assert.True(i < 4000, "it never happened");
            HalfTick(cursor);
        }
    }

    public Coordinates OnHisFrame(double x, double y)
    {
        return new Coordinates(Dog.X + Window.ToScreen(x), Dog.Y + Window.ToScreen(y));
    }

    private void HalfTick(Func<TimeSpan, Coordinates>? cursor)
    {
        TimeSpan half = Settings.TickInterval / 2;
        Time.Advance(half);
        Elapsed += half;
        if (cursor is not null)
        {
            Cursor.CursorAt(cursor(Elapsed), Dog, Window);
        }

        _tickNext = !_tickNext;
        if (!_tickNext && Player.Tick())
        {
            Stroking.Step();
        }
    }
}
