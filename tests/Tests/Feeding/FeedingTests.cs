using Microsoft.Extensions.Time.Testing;

using Core.Animation;
using Core.Feeding;
using Core.Pet;
using Core.Settings;

using Tests.Pet;
using Tests.Play;
using Tests.Settings;

using Meal = Core.Feeding.Feeding;

using static Tests.Ground.FullHdMonitor;
using static Tests.Pet.DogAtTwoTimes;

namespace Tests.Feeding;

public class FeedingTests
{
    private const int IdleFrames = 4;

    private static readonly double?[] Bowl5 = [5, 5, 5, 5, 5, 5, 5, 5];

    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.IdleLoop] = new(IdleFrames),
        [ClipNames.IdleBlink] = new(IdleFrames),
        [ClipNames.LookLoop] = new(4),
        [ClipNames.LookBlink] = new(4),
        [ClipNames.LookBack] = new(3),
        [ClipNames.PickUp] = new(3),
        [ClipNames.DraggedLoop] = new(8),
        [ClipNames.StartWalk] = new(6, Moves: [0.5, 0.5, 1, 1, 1.5, 1.5], Fps: 16),
        [ClipNames.WalkLoop] = new(16, Moves: [.. Enumerable.Repeat(2.0, 16)], Fps: 16),
        [ClipNames.StopWalk] = new(8, Moves: [1.5, 1.5, 1, 1, 0.5, 0.5, 0, 0], Fps: 16),
        [ClipNames.BowlLands] = new(6, BowlX: Bowl5[..6], BowlY: [-28, -15, -4, 0, -1, 0]),
        [ClipNames.EatStart] = new(5, BowlX: Bowl5[..5], BowlY: [0, 0, 0, 0, 0]),
        [ClipNames.EatLoop] = new(6, BowlX: Bowl5[..6], BowlY: [0, 0, 0, 0, 0, 0], BiteOnFrame: 0),
        [ClipNames.LickBowl] = new(12, Moves: [0, 0, 0, 0, 0, 0, -2, -2, -2, -2, -2, -2], BowlX: [5, 5, 5, 5, 5, 5, 5, 3, 1, -1, -3, -5], BowlY: [.. Enumerable.Repeat(0.0, 12)]),
        [ClipNames.PushLoop] = new(8, Moves: [.. Enumerable.Repeat(2.0, 8)], BowlX: [-7, -8, -8, -6, -7, -8, -8, -6], BowlY: [0, 0, 0, 0, 0, 0, 0, 0]),
        [ClipNames.PushEnd] = new(7, Moves: [1, 0, 0, 0, 0, 0, 0], BowlX: [-9, -16, -23, -29, -34, -38, null], BowlY: [0, 0, 0, 0, 0, 0, 0]),
    });

    private static readonly RondaSettings Quiet = CalmSettings.NoBlinksOrFidgets;

    private readonly PetStateMachine _pet = new();
    private readonly Turning _turning = new(Quiet);
    private readonly FakeTimeProvider _time = new();
    private readonly Hunger _hunger;
    private readonly ClipPlayer _player;
    private readonly Meal _feeding;
    private readonly List<string> _started = [];
    private Coordinates _position = new(300, 846);

    public FeedingTests()
    {
        _player = new ClipPlayer(Clips, Quiet, new Random(1));
        _hunger = new Hunger(new FakePetMemoryStore(), _time, Quiet);
        _feeding = new Meal(_pet, _player, Clips, _turning, _hunger, Quiet);
        _player.FrameStarted += (clip, frame) =>
        {
            if (frame == 0)
            {
                _started.Add(clip);
            }
        };
    }

    private void Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            NextFrame();
        }
    }

    private void NextFrame()
    {
        while (!_player.Tick())
        {
        }

        _position = _feeding.Step(_position, WorkArea, Window);
    }

    private void Until(Func<bool> done)
    {
        for (int i = 0; i < 5000 && !done(); i++)
        {
            NextFrame();
        }

        Assert.True(done());
    }

    private void ServeAndStart()
    {
        _feeding.Serve();
        _position = _feeding.Step(_position, WorkArea, Window);
    }

    private void EatWholeMeal()
    {
        ServeAndStart();
        Until(() => _pet.State == PetState.Idle);
    }

    private List<string> MealClips()
    {
        return [.. _started.SkipWhile(clip => clip is ClipNames.IdleLoop or ClipNames.IdleBlink).TakeWhile(clip => clip != ClipNames.IdleLoop)];
    }

    [Theory]
    [InlineData(300, Facing.Left)]
    [InlineData(1500, Facing.Right)]
    public void FacesTheNearerEdge(int x, Facing expected)
    {
        _position = new Coordinates(x, 846);
        _turning.Face(expected == Facing.Left ? Facing.Right : Facing.Left);

        ServeAndStart();
        Until(() => _player.CurrentClip == ClipNames.BowlLands);

        Assert.Equal(expected, _turning.Facing);
    }

    [Fact]
    public void EatsWhereHeStands()
    {
        ServeAndStart();
        Until(() => _player.CurrentClip == ClipNames.LickBowl);

        Assert.Equal(300, _position.X);
        Assert.DoesNotContain(ClipNames.StartWalk, _started);
    }

    [Theory]
    [InlineData(300, 24)]
    [InlineData(1500, -24)]
    public void KeepsHisWindowStillWhileHeBacksUpToTheBowl(int x, int backedUp)
    {
        _position = new Coordinates(x, 846);
        ServeAndStart();
        Until(() => _player.CurrentClip == ClipNames.LickBowl);

        List<int> drawn = [];
        while (_player.CurrentClip != ClipNames.PushLoop || _feeding.Shift != 0)
        {
            NextFrame();
            Assert.Equal(x, _position.X - Window.ToScreen(_feeding.Shift));
            drawn.Add(_position.X - x);
        }

        Assert.Equal(backedUp, drawn.MaxBy(Math.Abs));
        NextFrame();
        Assert.Equal(0, _feeding.Shift);
        Assert.NotEqual(x, _position.X);
    }

    [Fact]
    public void LandsTheBowlThenEats40BitesThenLicks()
    {
        EatWholeMeal();

        List<string> meal = MealClips();
        List<string> expected = [ClipNames.BowlLands, ClipNames.EatStart, .. Enumerable.Repeat(ClipNames.EatLoop, 40), ClipNames.LickBowl];
        Assert.Equal(expected, meal.Take(expected.Count));
    }

    [Fact]
    public void TakesOneBitePerLoop()
    {
        ServeAndStart();
        Until(() => _player.CurrentClip == ClipNames.EatStart);
        Assert.Equal(0, _feeding.Bites);

        Until(() => _player.CurrentClip == ClipNames.EatLoop);
        Assert.Equal(1, _feeding.Bites);

        Frames(6);
        Assert.Equal(2, _feeding.Bites);

        Until(() => _player.CurrentClip == ClipNames.LickBowl);
        Assert.Equal(40, _feeding.Bites);
        Assert.Equal(40, _feeding.Bowl!.FoodState);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(14, 1 - (0.55 / 3))]
    [InlineData(27, 1 - (0.55 * 2 / 3))]
    [InlineData(40, 0.45)]
    public void EachBiteIsALittleQuieterThanTheOneBefore(int bite, double loudness)
    {
        ServeAndStart();
        Until(() => _feeding.Bites == bite);

        Assert.Equal(loudness, _feeding.BiteLoudness, 6);
    }

    [Fact]
    public void ShowsTheBowlOnlyDuringTheMeal()
    {
        ServeAndStart();
        Assert.Null(_feeding.Bowl);

        Until(() => _player.CurrentClip == ClipNames.BowlLands);
        Assert.Equal(new BowlLook(5, 76 - 28, 0), _feeding.Bowl);
        NextFrame();
        Assert.Equal(new BowlLook(5, 76 - 15, 0), _feeding.Bowl);

        Until(() => _player.CurrentClip == ClipNames.LickBowl);
        Assert.Equal(new BowlLook(5, 76, 40), _feeding.Bowl);

        Until(() => _player.CurrentClip == ClipNames.PushEnd && _player.CurrentFrame == 5);
        Assert.Equal(new BowlLook(-38, 76, 40), _feeding.Bowl);

        NextFrame();
        Assert.Null(_feeding.Bowl);
    }

    [Theory]
    [InlineData(300, 10)]
    [InlineData(100, 3)]
    [InlineData(1500, 7)]
    [InlineData(20, 1)]
    public void PushesTheBowlUntilWithin15PixelsOfTheNearerEdgeThenGivesALastShove(int x, int pushes)
    {
        _position = new Coordinates(x, 846);

        EatWholeMeal();

        List<string> meal = MealClips();
        Assert.Equal(pushes, meal.Count(clip => clip == ClipNames.PushLoop));
        string[] ending = [ClipNames.LickBowl, .. Enumerable.Repeat(ClipNames.PushLoop, pushes), ClipNames.PushEnd];
        Assert.Equal(ending, meal.TakeLast(pushes + 2));
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Theory]
    [InlineData(300, 300 - (2 * ((10 * 16) - 12 + 1)))]
    [InlineData(1500, 1500 + (2 * ((7 * 16) - 12 + 1)))]
    public void EndsAtTheEdgeAfterPushing(int x, int expected)
    {
        _position = new Coordinates(x, 846);

        EatWholeMeal();

        Assert.Equal(expected, _position.X);
    }

    [Fact]
    public void CannotBeGrabbedOnceHeStartsPushing()
    {
        ServeAndStart();
        Until(() => _player.CurrentClip == ClipNames.LickBowl);
        Assert.Equal(PetState.Feeding, _pet.State);

        Until(() => _player.CurrentClip == ClipNames.PushLoop);
        Assert.Equal(PetState.Pushing, _pet.State);
        _pet.Handle(PetEvent.DragStarted);
        Assert.Equal(PetState.Pushing, _pet.State);

        Until(() => _pet.State == PetState.Idle);
        Assert.Equal(300 - (2 * ((10 * 16) - 12 + 1)), _position.X);
    }

    [Fact]
    public void GoesBackToIdleClipsAfterTheMeal()
    {
        EatWholeMeal();

        NextFrame();
        Assert.Equal(ClipNames.IdleLoop, _player.CurrentClip);
    }

    [Fact]
    public void ADragEndsTheMealAndTheBowlGoesAway()
    {
        ServeAndStart();
        Until(() => _player.CurrentClip == ClipNames.EatLoop);
        Coordinates heldAt = _position;

        _player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);
        _pet.Handle(PetEvent.DragStarted);
        Frames(20);

        Assert.Equal(0, _feeding.Bites);
        Assert.Null(_feeding.Bowl);
        Assert.Equal(heldAt, _position);
        Assert.DoesNotContain(ClipNames.EatLoop, _started.SkipWhile(clip => clip != ClipNames.PickUp));
    }

    [Fact]
    public void IgnoresServeWhileEating()
    {
        ServeAndStart();
        Until(() => _player.CurrentClip == ClipNames.EatLoop);
        _feeding.Serve();
        Until(() => _pet.State == PetState.Pushing);
        _feeding.Serve();
        Until(() => _pet.State == PetState.Idle);
        _time.Advance(Quiet.MealEvery);
        Frames(40);

        Assert.Single(_started, ClipNames.BowlLands);
    }

    [Fact]
    public void IgnoresServeWhileHeld()
    {
        _pet.Handle(PetEvent.DragStarted);
        _feeding.Serve();
        _pet.Handle(PetEvent.Dropped);
        _pet.Handle(PetEvent.Landed);
        Frames(40);

        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void WaitsSixHoursAfterAMealBeforeEatingAgain()
    {
        EatWholeMeal();

        _time.Advance(Quiet.MealEvery - TimeSpan.FromSeconds(1));
        ServeAndStart();
        Frames(40);
        Assert.Equal(PetState.Idle, _pet.State);

        _time.Advance(TimeSpan.FromSeconds(1));
        ServeAndStart();
        Frames(40);
        Assert.Equal(PetState.Feeding, _pet.State);
    }

    [Fact]
    public void TheWaitStartsWithTheLastBite()
    {
        ServeAndStart();
        Until(() => _feeding.Bites == Quiet.FeedBites - 1);
        Assert.True(_hunger.IsMealDue);

        Until(() => _feeding.Bites == Quiet.FeedBites);
        Assert.Equal(Quiet.MealEvery, _hunger.NextMealIn);
    }

    [Fact]
    public void AMealCutShortByADragDoesNotCount()
    {
        ServeAndStart();
        Until(() => _feeding.Bites == 10);

        _player.Play(ClipNames.PickUp, ClipNames.DraggedLoop);
        _pet.Handle(PetEvent.DragStarted);
        _pet.Handle(PetEvent.Dropped);
        _pet.Handle(PetEvent.Landed);
        ServeAndStart();
        Frames(20);

        Assert.True(_hunger.IsMealDue);
        Assert.Equal(PetState.Feeding, _pet.State);
    }

    [Fact]
    public void StartsAfterAWalkThatWasAlreadyGoing()
    {
        _pet.Handle(PetEvent.WanderDue);
        ServeAndStart();
        Frames(10);
        Assert.Equal(PetState.Walk, _pet.State);

        _pet.Handle(PetEvent.Arrived);
        NextFrame();

        Assert.Equal(PetState.Feeding, _pet.State);
    }

    [Fact]
    public void EatsAWholeMealWithTheRealClips()
    {
        ClipCatalog clips = FetchScene.Clips;
        PetStateMachine pet = new();
        ClipPlayer player = new(clips, Quiet, new Random(1));
        Meal feeding = new(pet, player, clips, new Turning(Quiet), new Hunger(new FakePetMemoryStore(), new FakeTimeProvider(), Quiet), Quiet);
        Coordinates position = new(700, 846);

        feeding.Serve();
        for (int i = 0; i < 5000 && (pet.State != PetState.Idle || i == 0); i++)
        {
            position = feeding.Step(position, WorkArea, Window);
            while (!player.Tick())
            {
            }
        }

        Assert.Equal(PetState.Idle, pet.State);
        Assert.Equal(40, feeding.Bites);
        Assert.InRange(position.X, 0, 2 * 15);
    }

    [Fact]
    public void TurnsBackFromLookingAtYouFirst()
    {
        _player.Play(ClipNames.LookLoop, ClipNames.LookLoop);

        EatWholeMeal();

        string[] expected = [ClipNames.LookBack, ClipNames.BowlLands];
        Assert.Equal(expected, MealClips().SkipWhile(clip => clip is ClipNames.LookLoop or ClipNames.LookBlink).Take(2));
    }
}
