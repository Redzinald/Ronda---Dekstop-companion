using Core.Animation;
using Core.BoneFetch;
using Core.DragAndDrop;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Menu;

public class LookAtYouTests
{
    private static readonly SpaceWithoutTaskbar WorkArea = new(0, 0, 1920, 1032);
    private static readonly DogWindowDimensions Window = new(192, 192);
    private static readonly Coordinates WindowPosition = new(400, 400);
    private static readonly SpritePoint Scruff = new(47, 28);
    private static readonly TimeSpan Never = TimeSpan.FromHours(1);

    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.IdleLoop] = new(4),
        [ClipNames.IdleBlink] = new(4),
        ["yawn"] = new(2),
        [ClipNames.LookTurn] = new(3),
        [ClipNames.LookLoop] = new(4),
        [ClipNames.LookBlink] = new(4),
        [ClipNames.LookBack] = new(2),
        [ClipNames.PickUp] = new(2, [Scruff, Scruff], [94, 94]),
        [ClipNames.DraggedLoop] = new(3, [Scruff, Scruff, Scruff], [94, 94, 94]),
        [ClipNames.DraggedBlink] = new(3, [Scruff, Scruff, Scruff], [94, 94, 94]),
        [ClipNames.FallStart] = new(2),
        [ClipNames.FallLoop] = new(2),
        [ClipNames.PushEnd] = new(3),
    });

    private static readonly RondaSettings Calm = new()
    {
        BlinkEveryMin = Never,
        BlinkEveryMax = Never,
        FidgetEveryMin = Never,
        FidgetEveryMax = Never,
        DraggedBlinkEverySwingsMin = 1000,
        DraggedBlinkEverySwingsMax = 1000,
    };

    private static readonly RondaSettings YawnsAfterOneSecond = Calm with
    {
        FidgetEveryMin = TimeSpan.FromSeconds(1),
        FidgetEveryMax = TimeSpan.FromSeconds(1),
        FidgetWeights = new Dictionary<string, int> { ["yawn"] = 1 },
    };

    private static (ClipPlayer Player, PetMenu Menu, GrabAndDrop GrabAndDrop, PetStateMachine Pet) Start(RondaSettings settings)
    {
        FakeTimeProvider time = new();
        PetStateMachine pet = new();
        ClipPlayer player = new(Clips, settings, new Random(1));
        GrabAndDrop grabAndDrop = new(pet, new Drag(new Turning(settings), time, settings), new Fall(time, settings), player, Clips, new BoneSpot(player, Clips, new Turning(settings), settings), time, settings);
        PetMenu menu = new(grabAndDrop, pet, settings);
        _ = new LookAtYou(menu, pet, player);
        return (player, menu, grabAndDrop, pet);
    }

    private static void Frames(ClipPlayer player, int count)
    {
        for (int started = 0; started < count;)
        {
            if (player.Tick())
            {
                started++;
            }
        }
    }

    [Fact]
    public void TurnsToYouAtOnceWhenTheMenuOpensWhileIdle()
    {
        (ClipPlayer player, PetMenu menu, _, _) = Start(Calm);
        Frames(player, 1);

        menu.Open();

        Assert.Equal(ClipNames.LookTurn, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);
    }

    [Fact]
    public void WatchesYouOnceTheTurnIsDone()
    {
        (ClipPlayer player, PetMenu menu, _, _) = Start(Calm);
        menu.Open();

        Frames(player, 3);
        Assert.Equal(ClipNames.LookLoop, player.CurrentClip);

        Frames(player, 8);
        Assert.Equal(ClipNames.LookLoop, player.CurrentClip);
    }

    [Fact]
    public void BlinksInPlaceOfOneWatchingCycle()
    {
        (ClipPlayer player, PetMenu menu, _, _) = Start(Calm with { BlinkEveryMin = TimeSpan.FromSeconds(1), BlinkEveryMax = TimeSpan.FromSeconds(1) });
        menu.Open();

        Frames(player, 7);
        Assert.Equal(ClipNames.LookLoop, player.CurrentClip);

        Frames(player, 4);
        Assert.Equal(ClipNames.LookBlink, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);

        Frames(player, 4);
        Assert.Equal(ClipNames.LookLoop, player.CurrentClip);
    }

    [Fact]
    public void TurnsBackAtOnceWhenTheMenuCloses()
    {
        (ClipPlayer player, PetMenu menu, _, _) = Start(Calm);
        menu.Open();
        Frames(player, 4);

        menu.Close();
        Assert.Equal(ClipNames.LookBack, player.CurrentClip);
        Assert.Equal(0, player.CurrentFrame);

        Frames(player, 2);
        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
    }

    [Fact]
    public void FinishesTurningToYouBeforeTurningBack()
    {
        (ClipPlayer player, PetMenu menu, _, _) = Start(Calm);
        menu.Open();
        Frames(player, 1);

        menu.Close();
        Assert.Equal(ClipNames.LookTurn, player.CurrentClip);

        Frames(player, 2);
        Assert.Equal(ClipNames.LookBack, player.CurrentClip);

        Frames(player, 2);
        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
    }

    [Fact]
    public void LetsAFidgetEndBeforeTurningToYou()
    {
        (ClipPlayer player, PetMenu menu, _, _) = Start(YawnsAfterOneSecond);
        Frames(player, 8);
        Assert.Equal("yawn", player.CurrentClip);

        menu.Open();
        Assert.Equal("yawn", player.CurrentClip);

        Frames(player, 2);
        Assert.Equal(ClipNames.LookTurn, player.CurrentClip);

        Frames(player, 3);
        Assert.Equal(ClipNames.LookLoop, player.CurrentClip);
    }

    [Fact]
    public void NeverTurnsWhenTheMenuClosesDuringTheFidget()
    {
        (ClipPlayer player, PetMenu menu, _, _) = Start(YawnsAfterOneSecond);
        Frames(player, 8);

        menu.Open();
        menu.Close();
        Frames(player, 2);

        Assert.Equal(ClipNames.IdleLoop, player.CurrentClip);
    }

    [Fact]
    public void DoesNotTurnWhileWalkingButTurnsWhenHeStops()
    {
        (ClipPlayer player, PetMenu menu, _, PetStateMachine pet) = Start(Calm);
        pet.Handle(PetEvent.WanderDue);

        menu.Open();
        Assert.NotEqual(ClipNames.LookTurn, player.CurrentClip);

        pet.Handle(PetEvent.Arrived);
        Assert.Equal(ClipNames.LookTurn, player.CurrentClip);
    }

    [Fact]
    public void TurnsToYouAgainWhenTheMealEndsWithTheMenuOpen()
    {
        (ClipPlayer player, PetMenu menu, _, PetStateMachine pet) = Start(Calm);
        menu.Open();
        pet.Handle(PetEvent.FoodServed);
        pet.Handle(PetEvent.PushStarted);
        player.Play(ClipNames.PushEnd, ClipNames.IdleLoop);
        Frames(player, 2);
        Assert.Equal(ClipNames.PushEnd, player.CurrentClip);

        pet.Handle(PetEvent.MealDone);
        Assert.Equal(ClipNames.PushEnd, player.CurrentClip);

        Frames(player, 1);
        Assert.Equal(ClipNames.LookTurn, player.CurrentClip);
    }

    [Fact]
    public void StaysInYourHandWhenADragClosesTheMenu()
    {
        (ClipPlayer player, PetMenu menu, GrabAndDrop grabAndDrop, _) = Start(Calm);
        menu.Open();
        Frames(player, 4);

        grabAndDrop.Press(new Coordinates(500, 500), WindowPosition, Window);
        grabAndDrop.Hold(new Coordinates(500, 490), WindowPosition, WorkArea, Window);
        Assert.False(menu.IsOpen);
        Assert.Equal(ClipNames.PickUp, player.CurrentClip);

        Frames(player, 2);
        Assert.Equal(ClipNames.DraggedLoop, player.CurrentClip);
    }
}
