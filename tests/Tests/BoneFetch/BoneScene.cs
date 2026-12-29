using Core.Animation;
using Core.Attention;
using Core.BoneCollect;
using Core.BoneFetch;
using Core.BowlFetch;
using Core.Clothes;
using Core.ClothesCollect;
using Core.DragAndDrop;
using Core.Duck;
using Core.Feeding;
using Core.Ground;
using Core.Hiding;
using Core.Menu;
using Core.NoGravity;
using Core.Pet;
using Core.Petting;
using Core.Play;
using Core.Presents;
using Core.Rest;
using Core.Rope;
using Core.Settings;
using Core.Shop;
using Core.Snacks;
using Core.Stats;
using Core.Tricks;
using Core.WindowGrab;

using Microsoft.Extensions.Time.Testing;

using Tests.Attention;
using Tests.Duck;
using Tests.Hiding;
using Tests.Menu.Scene;
using Tests.NoGravity;
using Tests.Pet;
using Tests.Play;
using Tests.Rest;
using Tests.Settings;
using Tests.Snacks;
using Tests.Tricks;
using Tests.WindowGrab;

namespace Tests.BoneFetch;

public class BoneScene
{
    public const int Width = 192;

    public static readonly SpaceWithoutTaskbar Main = FetchScene.WorkArea;
    public static readonly SpaceWithoutTaskbar LeftMonitor = new(-1920, 0, 1920, 1032);
    public static readonly SpaceWithoutTaskbar RightMonitor = new(1920, 0, 1920, 1032);

    private readonly FetchScene _scene;
    private readonly SpaceWithoutTaskbar _home;
    private int _refreshes;
    private readonly IReadOnlyList<SpaceWithoutTaskbar> _workAreas;

    public BoneScene(int dogX = 500, SpaceWithoutTaskbar? home = null, IReadOnlyList<SpaceWithoutTaskbar>? others = null, int seed = 1, bool walksAround = false, bool isHungry = false, bool learns = true, RondaSettings? settings = null)
    {
        _home = home ?? Main;
        _workAreas = [_home, .. others ?? []];
        _scene = new FetchScene(ClipNames.CatchLow, walksAround: walksAround, workAreas: _workAreas, settings: (settings ?? CalmSettings.NoBlinksOrFidgets).WhereHe(learns));
        Position = new Coordinates(dogX, FetchScene.StandingTop);
        Hiding = new FullscreenHiding(new FullscreenFinder(Foreground, Settings, Time), Pet, Menu);
        Idle = new FakeIdleMonitor(Time);
        Store = new FakePetMemoryStore(new PetMemory { Snacks = 5, DailyParcelTakenOn = DateOnly.FromDateTime(Time.GetLocalNow().DateTime) });
        Meters.SetForDebugging(energy: 100, mood: 100);
        Bones = new Bones(Store);
        Wardrobe = new Wardrobe(Store, Settings);
        Known = new KnownTricks(Store);
        Performing = new Performing(Pet, Player, FetchScene.Clips, Known);
        PawShaking = new PawShaking(Pet, Player, FetchScene.Clips, Turning, Cursor, Hiding, Time, Settings);
        HighFive = new HighFive(Player, Turning, Cursor, Time, Settings);
        WallFlip = new WallFlip(Pet, Performing, new WallFlipPlanner(FetchScene.Clips, Settings), Player, FetchScene.Clips, Turning);
        ClothesShow = new ClothesShow(new FakeSystemAnimations(), Performing, Time, Settings);
        Presents = new PresentSchedule(Meters, Store, Time, Settings, new Random(seed));
        Show = new BoneShow(new FakeSystemAnimations(), Time, Settings);
        Feeding = new Core.Feeding.Feeding(Pet, Player, FetchScene.Clips, Turning, isHungry ? Hunger : new Hunger(new FakePetMemoryStore(), Time, Settings), Settings);
        if (isHungry)
        {
            Hunger.SetLastMeal(Time.GetUtcNow() - Settings.FoodEmptyAfter);
        }

        Resting = new Resting(Pet, Player, FetchScene.Clips, Menu, Performing, Idle, _scene.Meters, Time, Settings, new Random(1));
        Clock = new BoneClock(Store, Meters, Time, Settings);
        BoneCollecting collecting = new(Bones, Show, Settings);
        PresentOpening opening = new(Presents, Wardrobe, ClothesShow, collecting, Settings, new Random(seed));
        Trip = new BoneTrip(Pet, Player, FetchScene.Clips, Turning, _scene.BoneSpot, GrabAndDrop, Menu, Hiding, _scene.Fetch, collecting, Clock, Presents, opening, _scene.Meters, Time, Settings, new Random(seed));
        Rope = new TugRope(_scene.RopeSpot, Turning, Cursor, Settings);
        Tug = new TugOfWar(Pet, Player, FetchScene.Clips, Turning, Rope, Cursor, Time, Settings, new Random(seed));
        Tug.HeMoved += dog => Position = dog;
        RopeTrip = new RopeTrip(Pet, Player, FetchScene.Clips, Turning, _scene.RopeSpot, Rope, Tug, GrabAndDrop, Trip, Menu, Hiding, _scene.Fetch, Meters, Cursor, Escape, Time, Settings);
        Duck = new SqueakyDuck(RoundDuck.Shape, Cursor, Time, Settings, new Random(seed));
        DuckPlay = new DuckPlay(Pet, Time, Settings);
        DuckTrip = new DuckTrip(Pet, Player, FetchScene.Clips, Turning, Duck, _scene.DuckSpot, DuckPlay, GrabAndDrop, Trip, Menu, Hiding, _scene.Fetch, Meters, Time, Settings, new Random(seed));
        Stroking = new Stroking(Pet, Player, FetchScene.Clips, _scene.Fetch, Ball, Time, Settings, new Random(1));
        Teaching = new Teaching(Known, Performing, Bones, new TeachChance(new CurrentStats(Meters, Hunger, Time, Settings), Known, Settings), Time, Settings, new Random(seed));
        TrickSign = new TrickSign(Performing, Player, FetchScene.Clips, SignFile.Show, new DayNightClock(Time, Settings), new FakeSystemAnimations(), Hiding);
        Raven = new Raven(Pet, Player, Turning, Hiding);
        Biscuit = new Biscuit(Cursor, Time, Settings);
        Snacks = new SnackStock(Store);
        Snacking = new Snacking(Pet, Player, FetchScene.Clips, Turning, new SnackAim(FetchScene.Clips), Biscuit, Snacks, Hiding, Time, Settings);
        SnackOffer = new SnackOffer(Pet, Player, Performing, Snacking, Snacks, Biscuit, Hiding, RightClicks, Time, Settings);
        Tiredness = new Tiredness(Meters, Pet, Player, _scene.Wandering, Resting, _scene.Fetch, Menu, Snacking, SnackOffer);
        User = new CurrentUserSettings(new FakeSettingsStore(new UserSettings { WalksAround = walksAround }));
        WalkToSpot walks = new(FetchScene.Clips, Turning);
        BowlTrip = new BowlTrip(Pet, Player, FetchScene.Clips, Turning, walks, Feeding, Stroking, Performing, Snacking, Resting, Menu, Hiding, Hunger, Meters, Idle, Cursor, User, Time, Settings, new Random(seed));
        ComingToYou coming = new(Pet, Player, walks, _scene.Wandering, new LookAtYou(Menu, Pet, Player), Menu, Hiding, _scene.Fetch, Ball, Meters, Idle, Cursor, User, Settings);
        WindowTrip = new WindowTrip(Pet, Player, FetchScene.Clips, Turning, Menu, Hiding, _scene.Fetch, Meters, Idle, Windows, new WindowGrabPlanner(FetchScene.Clips, Settings, new Random(seed)), new WindowInTeeth(Windows, FetchScene.Clips, Settings), new WindowGrabClock(GrabAndDrop, Menu, Pet, Time, Settings), User, Settings, new Random(seed));
        FloatEffects effects = new(new Random(seed));
        Body = new FloatingBody(FloatFile.Clips);
        NoGravity = new NoGravityTrip(Pet, Player, Turning, Wardrobe, Menu, Hiding, GrabAndDrop, _scene.Fall, FloatFile.Clips, Body, new Flight(Body, FloatFile.Clips, effects, Settings, new Random(seed)), new ScruffSwing(Body, effects, Settings), effects, Time, Settings, new Random(seed));
        Steps = new FrameSteps(_scene.Wandering, Feeding, Stroking, Performing, PawShaking, HighFive, WallFlip, new Kissing(Performing, Player, FetchScene.Clips, Turning, Hiding, Escape, Settings), new Stumble(Player, FetchScene.Clips, Turning), Raven, TrickSign, Teaching, Snacking, Resting, BallPlay, _scene.Fetch, _scene.ThrowWait, _scene.PutAway, DuckTrip, RopeTrip, Trip, BowlTrip, WindowTrip, NoGravity, Tiredness, coming, Hiding);
    }

    public Coordinates Position { get; private set; }

    public CurrentUserSettings User { get; }

    public KnownTricks Known { get; }

    public Performing Performing { get; }

    public TrickSign TrickSign { get; }

    public Raven Raven { get; }

    public PawShaking PawShaking { get; }

    public HighFive HighFive { get; }

    public WallFlip WallFlip { get; }

    public Teaching Teaching { get; }

    public Biscuit Biscuit { get; }

    public SnackStock Snacks { get; }

    public Snacking Snacking { get; }

    public SnackOffer SnackOffer { get; }

    public FakeRightClicks RightClicks { get; } = new();

    public FakeForegroundApp Foreground { get; } = new();

    public FullscreenHiding Hiding { get; }

    public FakeIdleMonitor Idle { get; }

    public FakePetMemoryStore Store { get; }

    public Bones Bones { get; }

    public Wardrobe Wardrobe { get; }

    public ClothesShow ClothesShow { get; }

    public PresentSchedule Presents { get; }

    public BoneClock Clock { get; }

    public Hunger Hunger => _scene.Hunger;

    public BoneSpot Spot => _scene.BoneSpot;

    public BoneShow Show { get; }

    public Core.Feeding.Feeding Feeding { get; }

    public Resting Resting { get; }

    public Tiredness Tiredness { get; }

    public Stroking Stroking { get; }

    public FakeMouseCursor Cursor { get; } = new(500);

    public FakeEscapeKey Escape { get; } = new();

    public FrameSteps Steps { get; }

    public FloatingBody Body { get; }

    public NoGravityTrip NoGravity { get; }

    public Meters Meters => _scene.Meters;

    public BoneTrip Trip { get; }

    public BowlTrip BowlTrip { get; }

    public TugRope Rope { get; }

    public TugOfWar Tug { get; }

    public RopeTrip RopeTrip { get; }

    public SqueakyDuck Duck { get; }

    public DuckPlay DuckPlay { get; }

    public DuckTrip DuckTrip { get; }

    public DuckSpot DuckSpot => _scene.DuckSpot;

    public RopeSpot RopeSpot => _scene.RopeSpot;

    public WindowTrip WindowTrip { get; }

    public FakeAppWindows Windows { get; } = new();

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

    public void GiveHimTheOfferedSnack()
    {
        _ = RunUntil(() => SnackOffer.IsOpen);
        SnackOffer.Accept();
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
        Land();
    }

    public void Refresh()
    {
        Time.Advance(Settings.TickInterval / 2);
        _refreshes++;
        if (_refreshes % 2 != 0)
        {
            _ = Tug.Follow();
        }
        else if (Player.Tick())
        {
            NextFrame();
        }
    }

    public void Land()
    {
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
            _ = Duck.Follow();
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
