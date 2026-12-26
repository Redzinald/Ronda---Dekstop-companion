using Core.Animation;
using Core.BoneFetch;
using Core.DragAndDrop;
using Core.Energy;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Settings;
using Core.Stats;
using Core.Wander;

using Microsoft.Extensions.Time.Testing;

using Tests.Play;
using Tests.Settings;

using static Tests.Ground.FullHdMonitor;
using static Tests.Pet.DogAtTwoTimes;

namespace Tests.Wander;

public class WanderingTests
{
    private const int IdleFrames = 4;

    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.IdleLoop] = new(IdleFrames),
        [ClipNames.IdleBlink] = new(IdleFrames),
        [ClipNames.PickUp] = new(3, Anchors: Scruffs(3)),
        [ClipNames.FallStart] = new(2),
        [ClipNames.FallLoop] = new(4),
        [ClipNames.Land] = new(9),
        [ClipNames.DraggedLoop] = new(8, Anchors: Scruffs(8)),
        [ClipNames.DraggedBlink] = new(8, Anchors: Scruffs(8)),
        [ClipNames.StartWalk] = new(6, Moves: [0.5, 0.5, 1, 1, 1.5, 1.5], Fps: 16),
        [ClipNames.WalkLoop] = new(16, Moves: [.. Enumerable.Repeat(2.0, 16)], Fps: 16),
        [ClipNames.StopWalk] = new(8, Moves: [1.5, 1.5, 1, 1, 0.5, 0.5, 0, 0], Fps: 16),
        [ClipNames.JumpForward] = new(28, Moves: [0, 0, 0, 0, 0, 0, 0, 0, 6, 5, 8, 7, 6, 6, 6, 5, 6, 5, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], Fps: 32),
    });

    private static readonly SpaceWithoutTaskbar NearTheRightEdge = new(1700, 0, 220, 1032);
    private static readonly SpaceWithoutTaskbar LowerMonitorOnTheRight = new(1920, 0, 1920, 1080);

    private static readonly RondaSettings OneCycleEveryTenSeconds = CalmSettings.NoBlinksOrFidgets with
    {
        WanderHabits = new Dictionary<EnergyLevel, WanderHabit>
        {
            [EnergyLevel.High] = new(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10), CyclesMin: 1, CyclesMax: 1),
            [EnergyLevel.Low] = new(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30), CyclesMin: 1, CyclesMax: 1),
            [EnergyLevel.VeryLow] = new(TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(60), CyclesMin: 1, CyclesMax: 1),
            [EnergyLevel.Strong] = new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), CyclesMin: 10, CyclesMax: 20),
        },
    };

    private readonly FakeTimeProvider _time = new();
    private readonly PetStateMachine _pet = new();
    private readonly CurrentUserSettings _user = new(new FakeSettingsStore(new UserSettings { Energy = EnergyLevel.High }));
    private readonly Turning _turning = new(OneCycleEveryTenSeconds);
    private readonly ClipPlayer _player;
    private readonly GrabAndDrop _grabAndDrop;
    private readonly PetMenu _menu;
    private readonly Meters _meters = new FetchScene(ClipNames.CatchLow).Meters;
    private readonly Wandering _wandering;
    private Coordinates _position = new(0, 846);

    private static List<SpritePoint> Scruffs(int frames)
    {
        return [.. Enumerable.Repeat(new SpritePoint(47, 28), frames)];
    }

    public WanderingTests()
    {
        _player = new ClipPlayer(Clips, OneCycleEveryTenSeconds, new Random(1));
        _grabAndDrop = new GrabAndDrop(_pet, new Drag(_turning, _time, OneCycleEveryTenSeconds), new Fall(_time, OneCycleEveryTenSeconds), _player, Clips, new BoneSpot(_player, Clips, _turning, OneCycleEveryTenSeconds), new Core.Rope.RopeSpot(_player, Clips, _turning, OneCycleEveryTenSeconds), new Core.Duck.DuckSpot(_player, Clips, _turning, OneCycleEveryTenSeconds), _time, OneCycleEveryTenSeconds);
        _menu = new PetMenu(_grabAndDrop, _pet, OneCycleEveryTenSeconds);
        _wandering = new Wandering(_pet, new WalkPlanner(Clips, new Random(1)), _player, Clips, _turning, _menu, _meters, OneCycleEveryTenSeconds, _user, _time, new Random(1));
    }

    private void ChooseEnergy(EnergyLevel level)
    {
        _user.Change(_user.Value with { Energy = level });
    }

    private void Frames(int count)
    {
        for (int started = 0; started < count;)
        {
            _time.Advance(OneCycleEveryTenSeconds.TickInterval);
            if (_player.Tick())
            {
                _position = _wandering.Step(_position, WorkArea, [WorkArea], Window);
                started++;
            }
        }
    }

    private void WaitUntilStartWalk()
    {
        while (_player.CurrentClip != ClipNames.StartWalk)
        {
            Frames(1);
        }
    }

    [Fact]
    public void StandsStillUntilTheWaitIsOver()
    {
        Frames(79);

        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(0, _position.X);
    }

    [Theory]
    [InlineData(50.1, 80)]
    [InlineData(50, 480)]
    public void WalksOneLevelCalmerFromFiftyEnergyDown(double energy, int frames)
    {
        ChooseEnergy(energy > 50 ? EnergyLevel.High : EnergyLevel.Low);
        _meters.SetForDebugging(energy, mood: 100);

        Frames(frames - 1);
        Assert.Equal(PetState.Idle, _pet.State);

        Frames(1);
        Assert.Equal(PetState.Walk, _pet.State);
    }

    [Fact]
    public void FinishesTheIdleCycleBeforeSettingOff()
    {
        Frames(80);
        Assert.Equal(PetState.Walk, _pet.State);
        Assert.Equal(ClipNames.IdleLoop, _player.CurrentClip);
        Assert.Equal(Facing.Left, _turning.Facing);

        Frames(IdleFrames);
        Assert.Equal(ClipNames.StartWalk, _player.CurrentClip);
        Assert.Equal(Facing.Right, _turning.Facing);
        Assert.Equal(0, _position.X);
    }

    [Fact]
    public void MovesAsEachFrameEndsEasingInAndOut()
    {
        WaitUntilStartWalk();
        List<int> steps = [];
        for (int i = 0; i < 6 + 16 + 8; i++)
        {
            int before = _position.X;
            Frames(1);
            steps.Add(_position.X - before);
        }

        int[] expected = [1, 1, 2, 2, 3, 3, .. Enumerable.Repeat(4, 16), 3, 3, 2, 2, 1, 1, 0, 0];
        Assert.Equal(expected, steps);
        Assert.Equal(846, _position.Y);
    }

    [Fact]
    public void StandsIdleAgainAfterTheWalk()
    {
        WaitUntilStartWalk();

        Frames(6 + 16 + 8);

        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(ClipNames.IdleLoop, _player.CurrentClip);
        Assert.Equal(44 * 2, _position.X);
    }

    [Fact]
    public void WaitsAgainBeforeTheNextWalk()
    {
        WaitUntilStartWalk();
        Frames(6 + 16 + 8);

        Frames(79);
        Assert.Equal(PetState.Idle, _pet.State);

        Frames(1);
        Assert.Equal(PetState.Walk, _pet.State);
    }

    [Fact]
    public void StopsAtOnceWhenGrabbedAndDoesNotFinishTheWalkAfterLanding()
    {
        WaitUntilStartWalk();
        Frames(6);
        int grabbedAt = _position.X;

        _grabAndDrop.Press(new Coordinates(grabbedAt + 90, 900), _position, Window);
        _grabAndDrop.Hold(new Coordinates(grabbedAt + 90, 890), _position, WorkArea, Window);
        Frames(20);
        Assert.Equal(PetState.Dragged, _pet.State);
        Assert.Equal(ClipNames.DraggedLoop, _player.CurrentClip);
        Assert.Equal(grabbedAt, _position.X);

        _grabAndDrop.Release(_position);
        _time.Advance(TimeSpan.FromSeconds(1));
        _grabAndDrop.FallStep(WorkArea, Window);
        Frames(40);
        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(ClipNames.IdleLoop, _player.CurrentClip);
        Assert.Equal(grabbedAt, _position.X);
    }

    [Fact]
    public void NeverSetsOffWhenWalkingAroundIsOff()
    {
        _user.Change(_user.Value with { WalksAround = false });

        Frames(1000);

        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(0, _position.X);
    }

    [Fact]
    public void StopsAtTheNextCleanStepWhenWalkingAroundIsTurnedOff()
    {
        ChooseEnergy(EnergyLevel.Strong);
        WaitUntilStartWalk();
        Frames(6 + 16 + 4);

        _user.Change(_user.Value with { WalksAround = false });
        Frames(11);
        Assert.Equal(ClipNames.StopWalk, _player.CurrentClip);

        Frames(8 + 1000);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void WaitsAFullRestWhenWalkingAroundIsTurnedBackOn()
    {
        _user.Change(_user.Value with { WalksAround = false });
        Frames(500);

        _user.Change(_user.Value with { WalksAround = true });
        Frames(79);
        Assert.Equal(PetState.Idle, _pet.State);

        Frames(1);
        Assert.Equal(PetState.Walk, _pet.State);
    }

    [Fact]
    public void DoesNotSetOffWhileTheMenuIsOpen()
    {
        _menu.Open();

        Frames(400);

        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(0, _position.X);
    }

    [Fact]
    public void WaitsAgainAfterTheMenuCloses()
    {
        Frames(70);
        _menu.Open();
        Frames(20);
        _menu.Close();

        Frames(79);
        Assert.Equal(PetState.Idle, _pet.State);

        Frames(1);
        Assert.Equal(PetState.Walk, _pet.State);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 11)]
    [InlineData(13, 2)]
    [InlineData(14, 1)]
    [InlineData(15, 1)]
    public void StopsAtTheFirstStepTheStopCanFollowWhenTheMenuOpens(int walkFrame, int framesUntilStop)
    {
        ChooseEnergy(EnergyLevel.Strong);
        WaitUntilStartWalk();
        Frames(6 + 16 + walkFrame);
        Assert.Equal(ClipNames.WalkLoop, _player.CurrentClip);
        Assert.Equal(walkFrame, _player.CurrentFrame);

        _menu.Open();
        Frames(framesUntilStop - 1);
        Assert.Equal(ClipNames.WalkLoop, _player.CurrentClip);

        Frames(1);
        Assert.Equal(ClipNames.StopWalk, _player.CurrentClip);
        Assert.Equal(0, _player.CurrentFrame);

        Frames(8);
        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(ClipNames.IdleLoop, _player.CurrentClip);
    }

    [Fact]
    public void StopsAfterTheFirstStepWhenTheMenuOpensWhileSettingOff()
    {
        ChooseEnergy(EnergyLevel.Strong);
        WaitUntilStartWalk();
        Frames(2);

        _menu.Open();
        Frames(4);
        Assert.Equal(ClipNames.StopWalk, _player.CurrentClip);
        Assert.Equal(0, _player.CurrentFrame);
    }

    [Fact]
    public void DoesNotStartTheWalkWhenTheMenuOpensBeforeTheFirstStep()
    {
        Frames(80);
        Assert.Equal(PetState.Walk, _pet.State);
        Assert.Equal(ClipNames.IdleLoop, _player.CurrentClip);

        _menu.Open();
        Frames(IdleFrames + 100);

        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(0, _position.X);
    }

    [Fact]
    public void WaitsFromTheLandingAfterBeingDropped()
    {
        Frames(70);
        _pet.Handle(PetEvent.DragStarted);
        _pet.Handle(PetEvent.Dropped);
        _pet.Handle(PetEvent.Landed);

        Frames(79);
        Assert.Equal(PetState.Idle, _pet.State);

        Frames(1);
        Assert.Equal(PetState.Walk, _pet.State);
    }

    [Fact]
    public void SetsOffAtOnceWhenMoreEnergyMeansTheWaitIsAlreadyOver()
    {
        Frames(40);

        ChooseEnergy(EnergyLevel.Strong);
        Frames(1);

        Assert.Equal(PetState.Walk, _pet.State);
    }

    [Fact]
    public void WaitsLongerWithLessEnergy()
    {
        Frames(40);

        ChooseEnergy(EnergyLevel.Low);
        Frames(199);
        Assert.Equal(PetState.Idle, _pet.State);

        Frames(1);
        Assert.Equal(PetState.Walk, _pet.State);
    }

    [Fact]
    public void FinishesTheWalkItIsOnWhenTheEnergyChanges()
    {
        WaitUntilStartWalk();
        Frames(5);

        ChooseEnergy(EnergyLevel.Low);
        Frames(25);

        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(44 * 2, _position.X);
    }

    [Fact]
    public void StaysPutWhenThereIsNoRoom()
    {
        SpaceWithoutTaskbar narrow = new(0, 0, 200, 1032);
        _time.Advance(TimeSpan.FromSeconds(30));

        Assert.Equal(_position, _wandering.Step(_position, narrow, [narrow], Window));
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Theory]
    [InlineData(192)]
    [InlineData(240)]
    [InlineData(288)]
    public void NeverWalksPastTheScreenEdge(int windowSize)
    {
        SpaceWithoutTaskbar workArea = new(-1000, 0, 1000, 1032);
        DogWindowDimensions window = new(windowSize, windowSize);
        ChooseEnergy(EnergyLevel.Strong);
        Coordinates position = new(-500, 700);
        HashSet<int> places = [];

        for (int i = 0; i < 40_000; i++)
        {
            _time.Advance(OneCycleEveryTenSeconds.TickInterval);
            if (_player.Tick())
            {
                position = _wandering.Step(position, workArea, [workArea], window);
            }

            places.Add(position.X);
            Assert.InRange(position.X, -1000, -windowSize);
        }

        Assert.True(places.Count > 50);
    }

    private List<Coordinates> JumpFrom(int x, Action? midAir = null)
    {
        Coordinates position = new(x, 846);
        List<Coordinates> jump = [];
        for (int i = 0; i < 4000 && (jump.Count == 0 || _player.CurrentClip == ClipNames.JumpForward); i++)
        {
            _time.Advance(OneCycleEveryTenSeconds.TickInterval);
            if (_player.Tick())
            {
                position = _wandering.Step(position, NearTheRightEdge, [NearTheRightEdge, LowerMonitorOnTheRight], Window);
                if (_player.CurrentClip == ClipNames.JumpForward)
                {
                    jump.Add(position);
                    if (jump.Count == 12)
                    {
                        midAir?.Invoke();
                    }
                }
            }
        }

        return [.. jump, position];
    }

    [Fact]
    public void JumpsOntoTheNextMonitorFromTheEdge()
    {
        List<Coordinates> jump = JumpFrom(1709);

        Assert.Equal(1920 - 123, jump[0].X);
        int[] xs = [.. Enumerable.Repeat(1797, 9), 1809, 1819, 1835, 1849, 1861, 1873, 1885, 1895, 1907, .. Enumerable.Repeat(1917, 11)];
        Assert.Equal(xs, jump.Select(position => position.X));
        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(Facing.Right, _turning.Facing);
    }

    [Fact]
    public void SpreadsTheLowerFloorOverTheFlight()
    {
        List<Coordinates> jump = JumpFrom(1709);

        int[] ys = [.. Enumerable.Repeat(846, 9), 852, 858, 864, 870, 876, 882, 888, .. Enumerable.Repeat(894, 13)];
        Assert.Equal(ys, jump.Select(position => position.Y));
    }

    [Fact]
    public void LeapsTheRestOfTheWayWhenHeStopsShortOfTheEdge()
    {
        List<Coordinates> jump = JumpFrom(1689);

        Assert.Equal(1920 - 123 - 20, jump[0].X);
        Assert.Equal(jump[0].X, jump[8].X);
        Assert.Equal(1917, jump[^1].X);
        Assert.Equal(894, jump[^1].Y);
    }

    [Fact]
    public void FinishesTheJumpWhenTheMenuOpensMidAir()
    {
        List<Coordinates> jump = JumpFrom(1709, _menu.Open);

        Assert.Equal(new Coordinates(1917, 894), jump[^1]);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void WalksLikeVeryLowWhileTiredWhateverTheSetting()
    {
        ChooseEnergy(EnergyLevel.Strong);
        _meters.SetForDebugging(energy: 19, mood: 100);

        Frames(59 * 8);
        Assert.Equal(PetState.Idle, _pet.State);

        Frames(8);
        Assert.Equal(PetState.Walk, _pet.State);
    }

    [Fact]
    public void EveryThirdWalkIsTooMuchWhileTired()
    {
        _meters.SetForDebugging(energy: 19, mood: 100);
        List<string> did = [];
        _wandering.TooTiredToWalk += () => did.Add("lies down");
        _pet.Entered += state =>
        {
            if (state == PetState.Walk)
            {
                did.Add("walks");
            }
        };

        while (did.Count < 6)
        {
            Frames(1);
        }

        Assert.Equal(["walks", "walks", "lies down", "walks", "walks", "lies down"], did);
    }
}
