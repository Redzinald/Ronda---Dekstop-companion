using Core.Animation;
using Core.BoneFetch;
using Core.DragAndDrop;
using Core.Ground;
using Core.Pet;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

using static Tests.Ground.FullHdMonitor;
using static Tests.Pet.DogAtTwoTimes;

namespace Tests.DragAndDrop;

public class GrabAndDropTests
{
    private static readonly SpritePoint Scruff = new(47, 28);
    private static readonly Coordinates WindowPosition = new(400, 400);

    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.IdleLoop] = new(4),
        [ClipNames.PickUp] = new(2, [new SpritePoint(40, 40), Scruff], [92, 94]),
        [ClipNames.DraggedLoop] = new(3, [Scruff, Scruff, Scruff], [94, 94, 94]),
        [ClipNames.DraggedBlink] = new(3, [Scruff, Scruff, Scruff], [94, 94, 94]),
        [ClipNames.Regrab] = new(2, [new SpritePoint(42, 30), Scruff], [93, 94]),
        [ClipNames.FallStart] = new(2, LowestRows: [93, 94]),
        [ClipNames.FallLoop] = new(2, LowestRows: [91, 91]),
        [ClipNames.Land] = new(3),
        [ClipNames.BoneHoldLoop] = new(2, BoneX: [15, 15], BoneY: [56, 56]),
    });

    private readonly FakeTimeProvider _time = new();
    private readonly PetStateMachine _pet = new();
    private readonly ClipPlayer _player;
    private readonly GrabAndDrop _grabAndDrop;

    public GrabAndDropTests()
    {
        RondaSettings settings = new() { Gravity = 2000 };
        Turning turning = new(settings);
        _player = new ClipPlayer(Clips, settings, new Random(1));
        _grabAndDrop = new GrabAndDrop(_pet, new Drag(turning, _time, settings), new Fall(_time, settings), _player, Clips, new BoneSpot(_player, Clips, turning, settings), new Core.Rope.RopeSpot(_player, Clips, turning, settings), new Core.Duck.DuckSpot(_player, Clips, turning, settings), _time, settings);
    }

    private void Press(int cursorX, int cursorY)
    {
        _grabAndDrop.Press(new Coordinates(cursorX, cursorY), WindowPosition, Window);
    }

    private Coordinates Hold(int cursorX, int cursorY)
    {
        return _grabAndDrop.Hold(new Coordinates(cursorX, cursorY), WindowPosition, WorkArea, Window);
    }

    private void PickUp()
    {
        Press(500, 500);
        Hold(500, 496);
    }

    private void NextFrame()
    {
        while (!_player.Tick())
        {
        }
    }

    [Fact]
    public void DoesNotLiftHimOnAPressAlone()
    {
        Press(500, 500);

        Assert.True(_grabAndDrop.IsPressed);
        Assert.False(_grabAndDrop.IsHeld);
        Assert.Equal(ClipNames.IdleLoop, _player.CurrentClip);
    }

    [Fact]
    public void StaysPutUntilThePointerMovesFarEnough()
    {
        Press(500, 500);

        Assert.Equal(WindowPosition, Hold(503, 497));
        Assert.False(_grabAndDrop.IsHeld);
    }

    [Fact]
    public void PicksHimUpOnceThePointerPullsHim()
    {
        Press(500, 500);

        Hold(500, 496);

        Assert.True(_grabAndDrop.IsHeld);
        Assert.Equal(PetState.Dragged, _pet.State);
        Assert.Equal(ClipNames.PickUp, _player.CurrentClip);
    }

    [Fact]
    public void DoesNotJumpWhenPickedUp()
    {
        Press(500, 500);

        Assert.Equal(WindowPosition, Hold(500, 496));
    }

    [Fact]
    public void LeavesHimWhereHeIsAfterAClick()
    {
        Press(500, 500);

        _grabAndDrop.Release(WindowPosition);

        Assert.False(_grabAndDrop.IsPressed);
        Assert.False(_grabAndDrop.IsFalling);
        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(ClipNames.IdleLoop, _player.CurrentClip);
    }

    [Fact]
    public void ADropWhileHeIsBusyChangesNothing()
    {
        _pet.Handle(PetEvent.WanderDue);

        _grabAndDrop.Drop(WindowPosition);

        Assert.Equal(PetState.Walk, _pet.State);
        Assert.False(_grabAndDrop.IsFalling);
        Assert.Equal(ClipNames.IdleLoop, _player.CurrentClip);
    }

    [Fact]
    public void ReportsAQuickPressAndReleaseAsAClick()
    {
        int clicks = 0;
        _grabAndDrop.Clicked += () => clicks++;

        Press(500, 500);
        _time.Advance(TimeSpan.FromMilliseconds(250));
        Hold(502, 501);
        _grabAndDrop.Release(WindowPosition);

        Assert.Equal(1, clicks);
    }

    [Theory]
    [InlineData(400 + 30, 400 + 112, true)]
    [InlineData(400 + 30 + 24, 400 + 112, true)]
    [InlineData(400 + 30 + 25, 400 + 112, false)]
    [InlineData(400 + 30 + 20, 400 + 112 + 20, false)]
    public void AClickWithin12SpritePixelsOfTheBoneIsOnTheBoneAndNotOnHim(int cursorX, int cursorY, bool onTheBone)
    {
        List<string> clicks = [];
        _grabAndDrop.Clicked += () => clicks.Add("him");
        _grabAndDrop.BoneClicked += () => clicks.Add("bone");
        _player.Play(ClipNames.BoneHoldLoop, ClipNames.BoneHoldLoop);

        Press(cursorX, cursorY);
        _grabAndDrop.Release(WindowPosition);

        Assert.Equal([onTheBone ? "bone" : "him"], clicks);
    }

    [Fact]
    public void ALongPressIsNotAClick()
    {
        int clicks = 0;
        _grabAndDrop.Clicked += () => clicks++;

        Press(500, 500);
        _time.Advance(TimeSpan.FromMilliseconds(251));
        _grabAndDrop.Release(WindowPosition);

        Assert.Equal(0, clicks);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void ADragIsNotAClick()
    {
        int clicks = 0;
        _grabAndDrop.Clicked += () => clicks++;

        PickUp();
        _grabAndDrop.Release(WindowPosition);

        Assert.Equal(0, clicks);
    }

    [Fact]
    public void CannotBeGrabbedOrClickedWhilePushingTheBowl()
    {
        int clicks = 0;
        _grabAndDrop.Clicked += () => clicks++;
        _pet.Handle(PetEvent.FoodServed);
        _pet.Handle(PetEvent.PushStarted);

        Press(500, 500);
        Assert.False(_grabAndDrop.IsPressed);
        Assert.Equal(WindowPosition, Hold(500, 400));
        _grabAndDrop.Release(WindowPosition);

        Assert.Equal(0, clicks);
        Assert.Equal(PetState.Pushing, _pet.State);
        Assert.Equal(ClipNames.IdleLoop, _player.CurrentClip);
    }

    [Fact]
    public void APressFromBeforeThePushCannotGrabOrClickHim()
    {
        int clicks = 0;
        _grabAndDrop.Clicked += () => clicks++;
        _pet.Handle(PetEvent.FoodServed);
        Press(500, 500);

        _pet.Handle(PetEvent.PushStarted);
        Assert.Equal(WindowPosition, Hold(500, 400));
        _grabAndDrop.Release(WindowPosition);

        Assert.Equal(0, clicks);
        Assert.Equal(PetState.Pushing, _pet.State);
    }

    [Fact]
    public void CatchingHimMidAirIsNotAClick()
    {
        int clicks = 0;
        _grabAndDrop.Clicked += () => clicks++;
        _grabAndDrop.Drop(new Coordinates(500, 100));

        Press(500, 500);
        _grabAndDrop.Release(WindowPosition);

        Assert.Equal(0, clicks);
    }

    [Fact]
    public void CatchesHimMidAirWithRegrab()
    {
        _grabAndDrop.Drop(new Coordinates(500, 100));

        Press(500, 500);

        Assert.True(_grabAndDrop.IsHeld);
        Assert.False(_grabAndDrop.IsFalling);
        Assert.Equal(ClipNames.Regrab, _player.CurrentClip);
    }

    [Fact]
    public void StartsFallingWhenLetGo()
    {
        PickUp();

        _grabAndDrop.Release(WindowPosition);

        Assert.False(_grabAndDrop.IsPressed);
        Assert.False(_grabAndDrop.IsHeld);
        Assert.True(_grabAndDrop.IsFalling);
        Assert.Equal(ClipNames.FallStart, _player.CurrentClip);
    }

    [Fact]
    public void GoesFromDraggedToFallingToIdle()
    {
        PickUp();
        Assert.Equal(PetState.Dragged, _pet.State);

        _grabAndDrop.Release(WindowPosition);
        Assert.Equal(PetState.Falling, _pet.State);

        _time.Advance(TimeSpan.FromSeconds(5));
        _grabAndDrop.FallStep(WorkArea, Window);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void LandsStandingOnTheGroundAndPlaysLand()
    {
        _grabAndDrop.Drop(new Coordinates(500, 100));
        _time.Advance(TimeSpan.FromSeconds(5));

        Coordinates position = _grabAndDrop.FallStep(WorkArea, Window);

        Assert.Equal(new Coordinates(500, 1032 - 186), position);
        Assert.False(_grabAndDrop.IsFalling);
        Assert.Equal(ClipNames.Land, _player.CurrentClip);
    }

    [Fact]
    public void HoldsHimByTheScruffOfTheCurrentFrame()
    {
        PickUp();
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(new Coordinates(500 - 80, 500 - 80), Hold(500, 500));

        NextFrame();
        Assert.Equal(new Coordinates(500 - 94, 500 - 56), Hold(500, 500));
    }

    [Fact]
    public void KeepsTheCurrentFramesLowestRowAboveTheGround()
    {
        PickUp();
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(1032 - 186, Hold(500, 1060).Y);

        NextFrame();
        Assert.Equal(1032 - 190, Hold(500, 1060).Y);
    }
}
