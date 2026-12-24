using Core.Animation;
using Core.Attention;
using Core.BoneCollect;
using Core.BoneFetch;
using Core.Clothes;
using Core.ClothesCollect;
using Core.DragAndDrop;
using Core.Feeding;
using Core.Ground;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Petting;
using Core.Play;
using Core.Presents;
using Core.Rest;
using Core.Settings;
using Core.Shop;
using Core.Stats;
using Core.Tricks;

using Microsoft.Extensions.Time.Testing;

using Tests.Attention;
using Tests.Hiding;
using Tests.Menu.Scene;
using Tests.Pet;
using Tests.Play;
using Tests.Rest;
using Tests.Settings;

namespace Tests.BoneFetch;

public class BoneScene
{
    public const int Width = 192;

    public static readonly SpaceWithoutTaskbar Main = FetchScene.WorkArea;
    public static readonly SpaceWithoutTaskbar LeftMonitor = new(-1920, 0, 1920, 1032);
    public static readonly SpaceWithoutTaskbar RightMonitor = new(1920, 0, 1920, 1032);

    private readonly FetchScene _scene;
    private readonly SpaceWithoutTaskbar _home;
    private readonly IReadOnlyList<SpaceWithoutTaskbar> _workAreas;

    public BoneScene(int dogX = 500, SpaceWithoutTaskbar? home = null, IReadOnlyList<SpaceWithoutTaskbar>? others = null, int seed = 1, bool walksAround = false)
    {
        _home = home ?? Main;
        _workAreas = [_home, .. others ?? []];
        _scene = new FetchScene(ClipNames.CatchLow, walksAround: walksAround, workAreas: _workAreas);
        Position = new Coordinates(dogX, FetchScene.StandingTop);
        Hiding = new FullscreenHiding(new FullscreenFinder(Foreground, Settings, Time), Pet, Menu);
        Idle = new FakeIdleMonitor(Time);
        Bones = new Bones(Store);
        Wardrobe = new Wardrobe(Store, Settings);
        ClothesShow = new ClothesShow(new FakeSystemAnimations(), Time, Settings);
        Presents = new PresentSchedule(Meters, Store, Time, Settings, new Random(seed));
        Show = new BoneShow(new FakeSystemAnimations(), Time, Settings);
        Feeding = new Core.Feeding.Feeding(Pet, Player, FetchScene.Clips, Turning, new Hunger(new FakePetMemoryStore(), Time, Settings), Settings);
        Resting = new Resting(Pet, Player, FetchScene.Clips, Menu, Idle, _scene.Meters, Time, Settings, new Random(1));
        BoneCollecting collecting = new(Bones, Show, Settings);
        PresentOpening opening = new(Presents, Wardrobe, ClothesShow, collecting, Settings, new Random(seed));
        Trip = new BoneTrip(Pet, Player, FetchScene.Clips, Turning, _scene.BoneSpot, GrabAndDrop, Menu, Hiding, _scene.Fetch, collecting, Presents, opening, _scene.Meters, Time, Settings, new Random(seed));
        Tiredness = new Tiredness(Meters, Pet, Player, _scene.Wandering, Resting, _scene.Fetch, Menu);
        Stroking = new Stroking(Pet, Player, FetchScene.Clips, _scene.Fetch, Ball, Time, Settings, new Random(1));
        KnownTricks known = new(Store);
        Performing = new Performing(Pet, Player, FetchScene.Clips, known);
        Teaching = new Teaching(known, Performing, Bones, Time, Settings);
        CurrentUserSettings user = new(new FakeSettingsStore(new UserSettings { WalksAround = walksAround }));
        ComingToYou coming = new(Pet, Player, new WalkToSpot(FetchScene.Clips, Turning), _scene.Wandering, new LookAtYou(Menu, Pet, Player), Menu, Hiding, _scene.Fetch, Ball, Meters, Idle, Cursor, user, Settings);
        Steps = new FrameSteps(_scene.Wandering, Feeding, Stroking, Performing, Teaching, Resting, BallPlay, _scene.Fetch, _scene.ThrowWait, _scene.PutAway, Trip, Tiredness, coming, Hiding);
    }

    public Coordinates Position { get; private set; }

    public Performing Performing { get; }

    public Teaching Teaching { get; }

    public FakeForegroundApp Foreground { get; } = new();

    public FullscreenHiding Hiding { get; }

    public FakeIdleMonitor Idle { get; }

    public FakePetMemoryStore Store { get; } = new();

    public Bones Bones { get; }

    public Wardrobe Wardrobe { get; }

    public ClothesShow ClothesShow { get; }

    public PresentSchedule Presents { get; }

    public BoneSpot Spot => _scene.BoneSpot;

    public BoneShow Show { get; }

    public Core.Feeding.Feeding Feeding { get; }

    public Resting Resting { get; }

    public Tiredness Tiredness { get; }

    public Stroking Stroking { get; }

    public FakeMouseCursor Cursor { get; } = new(500);

    public FrameSteps Steps { get; }

    public Meters Meters => _scene.Meters;

    public BoneTrip Trip { get; }

    public RondaSettings Settings => _scene.Settings;

    public FakeTimeProvider Time => _scene.Time;

    public PetStateMachine Pet => _scene.Pet;

    public Turning Turning => _scene.Turning;

    public ClipPlayer Player => _scene.Player;

    public PetMenu Menu => _scene.Menu;

    public Ball Ball => _scene.Ball;

    public BallPlay BallPlay => _scene.Play;

    public Fetch Fetch => _scene.Fetch;

    public GrabAndDrop GrabAndDrop => _scene.GrabAndDrop;

    public List<string> Started => _scene.Started;

    public Coordinates Bone
    {
        get
        {
            Coordinates? bone = _scene.BoneSpot.BoneAt(Position, FetchScene.Window);
            Assert.NotNull(bone);
            return bone;
        }
    }

    public void NextFrame()
    {
        Position = Steps.Step(Position, _home, _workAreas, FetchScene.Window);
    }

    public void Run(TimeSpan duration, bool userIsActive = true)
    {
        RunWhile(() => true, duration, userIsActive);
    }

    public TimeSpan RunUntil(Func<bool> done, bool userIsActive = true)
    {
        TimeSpan took = RunWhile(() => !done(), TimeSpan.FromMinutes(40), userIsActive);
        Assert.True(done(), "it never happened");
        return took;
    }

    public TimeSpan RunUntil(string clip)
    {
        return RunUntil(() => Player.CurrentClip == clip);
    }

    public TimeSpan RunUntil(PetState state)
    {
        return RunUntil(() => Pet.State == state);
    }

    public void ClickOnTheBone()
    {
        Click(Bone);
    }

    public void ClickOnHisBack()
    {
        Click(FetchScene.Window.CenterOf(Position));
    }

    public void PickUpAndDrop()
    {
        Coordinates cursor = FetchScene.Window.CenterOf(Position);
        GrabAndDrop.Press(cursor, Position, FetchScene.Window);
        Position = GrabAndDrop.Hold(cursor with { Y = cursor.Y - 60 }, Position, _home, FetchScene.Window);
        Assert.Equal(PetState.Dragged, Pet.State);
        Run(TimeSpan.FromSeconds(1));
        Position = GrabAndDrop.Hold(new Coordinates(900, 500), Position, _home, FetchScene.Window);
        GrabAndDrop.Release(Position);
        while (GrabAndDrop.IsFalling)
        {
            Time.Advance(TimeSpan.FromMilliseconds(16));
            Position = GrabAndDrop.FallStep(_home, FetchScene.Window);
        }
    }

    private void Click(Coordinates cursor)
    {
        GrabAndDrop.Press(cursor, Position, FetchScene.Window);
        GrabAndDrop.Release(Position);
    }

    private TimeSpan RunWhile(Func<bool> goOn, TimeSpan atMost, bool userIsActive)
    {
        TimeSpan ran = TimeSpan.Zero;
        while (goOn() && ran < atMost)
        {
            Time.Advance(Settings.TickInterval);
            ran += Settings.TickInterval;
            _ = Ball.Step(_workAreas);
            if (userIsActive)
            {
                Idle.Input();
            }

            if (Player.Tick())
            {
                NextFrame();
            }
        }

        return ran;
    }
}
