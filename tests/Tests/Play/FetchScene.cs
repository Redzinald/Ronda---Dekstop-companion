using Core.Animation;
using Core.BoneFetch;
using Core.DragAndDrop;
using Core.Duck;
using Core.Energy;
using Core.Feeding;
using Core.Ground;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Play;
using Core.Rope;
using Core.Settings;
using Core.Stats;
using Core.Wander;

using Microsoft.Extensions.Time.Testing;

using Tests.Ground;
using Tests.Hiding;
using Tests.Pet;
using Tests.Rest;
using Tests.Settings;
using Tests.Tricks;

namespace Tests.Play;

public class FetchScene
{
    public const int StandingTop = 1032 - 186;
    public const int Floor = 1032 - 18;

    public static readonly SpaceWithoutTaskbar WorkArea = FullHdMonitor.WorkArea;
    public static readonly DogWindowDimensions Window = DogAtTwoTimes.Window;
    public static readonly ClipCatalog Clips = ClipCatalog.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Animation", "ronda_anim.json"))).With(KissFile.Show.Clips);

    public FetchScene(string throwFor, int dogX = 500, bool walksAround = false, IReadOnlyList<SpaceWithoutTaskbar>? workAreas = null, RondaSettings? settings = null)
    {
        WorkAreas = workAreas ?? [WorkArea];
        Settings = (settings ?? CalmSettings.NoBlinksOrFidgets) with
        {
            BallThrowWeights = new Dictionary<string, int> { [throwFor] = 1 },
        };
        Turning = new Turning(Settings);
        Player = new ClipPlayer(Clips, Settings, new Random(1));
        BoneSpot = new BoneSpot(Player, Clips, Turning, Settings);
        RopeSpot = new RopeSpot(Player, Clips, Turning, Settings);
        DuckSpot = new DuckSpot(Player, Clips, Turning, Settings);
        Fall = new Fall(Time, Settings);
        GrabAndDrop = new GrabAndDrop(Pet, new Drag(Turning, Time, Settings), Fall, Player, Clips, BoneSpot, RopeSpot, DuckSpot, Time, Settings);
        Menu = new PetMenu(GrabAndDrop, Pet, Settings);
        CurrentUserSettings user = new(new FakeSettingsStore(new UserSettings { WalksAround = walksAround, Energy = EnergyLevel.Strong }));
        FakePetMemoryStore store = new(new PetMemory { LastMealAt = Time.GetUtcNow() });
        Hunger = new Hunger(store, Time, Settings);
        FullscreenHiding hiding = new(new FullscreenFinder(new FakeForegroundApp(), Settings, Time), Pet, Menu);
        Meters = new Meters(store, Hunger, Pet, new FakeIdleMonitor(Time), hiding, Time, Settings);
        Wandering = new Wandering(Pet, new WalkPlanner(Clips, new Random(1)), Player, Clips, Turning, Menu, Meters, Settings, user, Time, new Random(1));
        Ball = new Ball(Time, Settings);
        Planner = new CatchPlanner(Clips, Settings);
        Play = new BallPlay(Ball, Turning, Pet, Player, Planner, Meters, Settings, new Random(1));
        Fetch = new Fetch(Pet, Player, Clips, Turning, Ball, Planner, Wandering, Menu, Meters, Settings);
        ThrowWait = new ThrowWait(Pet, Player, Clips, Turning, Ball, Wandering, Menu, Meters, Time, Settings);
        PutAway = new BallPutAway(Ball, Pet, Time, Settings);
        Position = new Coordinates(dogX, StandingTop);
        Player.FrameStarted += (clip, frame) =>
        {
            if (frame == 0)
            {
                Started.Add(clip);
            }
        };
    }

    public RondaSettings Settings { get; }

    public Fall Fall { get; }

    public IReadOnlyList<SpaceWithoutTaskbar> WorkAreas { get; }

    public SpaceWithoutTaskbar AreaUnderHim => WorkAreas.MaxBy(area => Overlap(area, Position))!;

    public FakeTimeProvider Time { get; } = new();

    public PetStateMachine Pet { get; } = new();

    public Turning Turning { get; }

    public ClipPlayer Player { get; }

    public BoneSpot BoneSpot { get; }

    public RopeSpot RopeSpot { get; }

    public DuckSpot DuckSpot { get; }

    public GrabAndDrop GrabAndDrop { get; }

    public PetMenu Menu { get; }

    public Hunger Hunger { get; }

    public Meters Meters { get; }

    public Wandering Wandering { get; }

    public Ball Ball { get; }

    public CatchPlanner Planner { get; }

    public BallPlay Play { get; }

    public Fetch Fetch { get; }

    public ThrowWait ThrowWait { get; }

    public BallPutAway PutAway { get; }

    public List<string> Started { get; } = [];

    public List<(string Clip, int Frame, int X)> Track { get; } = [];

    public Coordinates Position { get; private set; }

    public Coordinates? BallOnTheCatchFrame { get; private set; }

    public Coordinates? MouthOnTheCatchFrame { get; private set; }

    public IEnumerable<string> StartedSinceTheRun => Started.SkipWhile(clip => clip != ClipNames.StartRun);

    public void Frames(int count)
    {
        for (int started = 0; started < count;)
        {
            for (int refresh = 0; refresh < 4; refresh++)
            {
                Time.Advance(Settings.TickInterval / 4);
                _ = Ball.Step(WorkAreas);
            }

            if (Player.Tick())
            {
                started++;
                NextFrame();
            }
        }
    }

    public void FramesUntil(Func<bool> done)
    {
        for (int frame = 0; !done(); frame++)
        {
            Assert.True(frame < 1000, "it never happened");
            Frames(1);
        }
    }

    public void LetTheBallComeToRest()
    {
        while (Ball.IsMoving)
        {
            Time.Advance(Settings.TickInterval);
            _ = Ball.Step(WorkAreas);
        }
    }

    private void NextFrame()
    {
        bool catchFrame = Clips.CatchFrameOf(Player.CurrentClip) == Player.CurrentFrame;
        Coordinates ball = Ball.Center;
        SpaceWithoutTaskbar area = AreaUnderHim;
        Play.Step(Position, area, Window);
        Position = Fetch.Step(Position, area, WorkAreas, Window);
        ThrowWait.Step(Position, area, WorkAreas, Window);
        PutAway.Step();
        Position = Wandering.Step(Position, area, [.. WorkAreas], Window);
        Track.Add((Player.CurrentClip, Player.CurrentFrame, Position.X));
        if (catchFrame && Ball.IsWithRonda)
        {
            BallOnTheCatchFrame = ball;
            MouthOnTheCatchFrame = Ball.Center;
        }
    }

    private static int Overlap(SpaceWithoutTaskbar area, Coordinates dog)
    {
        int width = Math.Min(area.Right, dog.X + Window.Width) - Math.Max(area.X, dog.X);
        int height = Math.Min(area.Bottom, dog.Y + Window.Height) - Math.Max(area.Y, dog.Y);
        return Math.Max(0, width) * Math.Max(0, height);
    }
}
