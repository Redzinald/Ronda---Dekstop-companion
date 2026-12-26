using Core.Animation;
using Core.Clothes;
using Core.ClothesCollect;
using Core.Ground;
using Core.Pet;
using Core.Settings;
using Core.Tricks;

using Microsoft.Extensions.Time.Testing;

using Tests.Ground;
using Tests.Menu.Scene;
using Tests.Pet;
using Tests.Play;

namespace Tests.ClothesCollect;

public class ClothesShowTests
{
    private const double Scale = 2;

    private static readonly SpaceWithoutTaskbar Main = FullHdMonitor.WorkArea;
    private static readonly Coordinates Button = new(1500, 800);
    private static readonly Coordinates Middle = new(960, 516 - 12);
    private static readonly Coordinates PieceInFrame = new(192, 128);
    private static readonly ClothesItem Cone = new(ClothesPiece.Cone);
    private static readonly ClothesItem Scarf = new(ClothesPiece.Scarf, ClothesColour.Charcoal);
    private static readonly ClothesItem Raincoat = new(ClothesPiece.Raincoat, ClothesColour.Yellow);

    private readonly FakeTimeProvider _time = new();
    private readonly FakeSystemAnimations _animations = new();
    private readonly PetStateMachine _pet = new();
    private readonly ClipPlayer _player;
    private readonly Performing _performing;
    private readonly ClothesShow _show;
    private readonly List<(string What, Coordinates At)> _heard = [];
    private int _barks;

    public ClothesShowTests()
    {
        RondaSettings settings = new();
        _player = new ClipPlayer(FetchScene.Clips, settings, new Random(1));
        _player.FrameStarted += (clip, frame) => _barks += clip == ClipNames.HappyBarkOnce && frame == 0 ? 1 : 0;
        _performing = new Performing(_pet, _player, FetchScene.Clips, new KnownTricks(new FakePetMemoryStore()));
        _show = new ClothesShow(_animations, _performing, _time, settings);
        _show.TookOff += at => _heard.Add(("took off", at));
        _show.Landed += at => _heard.Add(("landed", at));
    }

    private ClothesShowLook? After(double seconds)
    {
        _time.Advance(TimeSpan.FromSeconds(seconds));
        return _show.Step();
    }

    private int BarksWithin(double seconds)
    {
        for (int i = 0; i < seconds * 32; i++)
        {
            _ = After(1 / 32.0);
            _ = _player.Tick();
            _performing.Step();
        }

        return _barks;
    }

    [Fact]
    public void BarksOnceASecondAfterTheFirstPieceOfACostumeLands()
    {
        _show.Add([Raincoat, Scarf], Button, Main, Scale);
        _show.Step();

        Assert.Equal(0, BarksWithin(2.9));
        Assert.Equal(1, BarksWithin(3));
        Assert.Equal(1, BarksWithin(10));
        Assert.Equal(PetState.Idle, _pet.State);

        _show.Add([Cone], Button, Main, Scale);
        Assert.Equal(2, BarksWithin(6));
    }

    [Theory]
    [InlineData(PetState.Dragged)]
    [InlineData(PetState.Resting)]
    public void DoesNotBarkLaterWhenHeIsHeldOrLyingASecondAfterItLands(PetState state)
    {
        _show.Add([Cone], Button, Main, Scale);
        _show.Step();
        Assert.Equal(0, BarksWithin(2.5));
        _pet.Handle(state == PetState.Dragged ? PetEvent.DragStarted : PetEvent.RestStarted);
        _ = BarksWithin(1);

        _pet.Handle(PetEvent.Dropped);
        _pet.Handle(PetEvent.Landed);
        _pet.Handle(PetEvent.RestDone);

        Assert.Equal(PetState.Idle, _pet.State);
        Assert.Equal(0, BarksWithin(5));
    }

    [Fact]
    public void EveryPieceOfACostumeTakesOffAndLandsOnce()
    {
        _show.Add([Raincoat, Scarf], Button, Main, Scale);
        _show.Step();
        Assert.Equal([("took off", Button)], _heard);

        _ = BarksWithin(4);
        Assert.Equal([("took off", Button), ("landed", Middle)], _heard);

        _ = BarksWithin(10);
        Assert.Equal([("took off", Button), ("landed", Middle), ("took off", Button), ("landed", Middle)], _heard);
    }

    [Fact]
    public void EveryPieceOnlyLandsWithWindowsAnimationsOff()
    {
        _animations.AreOn = false;
        _show.Add([Raincoat, Scarf], Button, Main, Scale);
        _show.Step();
        Assert.Equal([("landed", Middle)], _heard);

        _ = BarksWithin(10);
        Assert.Equal([("landed", Middle), ("landed", Middle)], _heard);
    }

    [Fact]
    public void ShowsNothingUntilAPieceIsBought()
    {
        Assert.Null(_show.Step());
    }

    [Fact]
    public void FliesFromTheButtonToTheMiddleIn2Seconds()
    {
        _show.Add([Cone], Button, Main, Scale);

        Assert.Equal(new ClothesShowLook(Cone, 0, Button, Button - PieceInFrame), _show.Step());
        Assert.Equal(47, After(1.999)?.Frame);
        Assert.Equal(new ClothesShowLook(Cone, 48, Middle, Middle - PieceInFrame), After(0.001));
    }

    [Fact]
    public void PlaysTheShineOnceAt16FpsAndIsThenOver()
    {
        _show.Add([Cone], Button, Main, Scale);
        _show.Step();

        List<int> frames = [];
        for (ClothesShowLook? look = After(2); look is not null; look = After(1 / 16.0))
        {
            Assert.Equal(Middle, look.PieceCenter);
            frames.Add(look.Frame);
        }

        Assert.Equal(Enumerable.Range(48, 40), frames);
    }

    [Fact]
    public void ShowsThePiecesOfACostumeOneAfterAnother()
    {
        _show.Add([Raincoat, Scarf], Button, Main, Scale);

        Assert.Equal(Raincoat, _show.Step()?.Item);
        Assert.Equal(Raincoat, After(4.49)?.Item);
        Assert.Equal(new ClothesShowLook(Scarf, 0, Button, Button - PieceInFrame), After(0.01));
        Assert.Null(After(4.5));
    }

    [Fact]
    public void APieceBoughtMeanwhileWaitsAndFliesFromItsOwnButtonOnItsOwnMonitor()
    {
        SpaceWithoutTaskbar left = new(-1920, 0, 1920, 1040);
        Coordinates secondButton = new(-400, 700);
        _show.Add([Cone], Button, Main, Scale);
        _show.Step();
        _time.Advance(TimeSpan.FromSeconds(1));

        _show.Add([Scarf], secondButton, left, Scale);

        Assert.Equal(Cone, _show.Step()?.Item);
        Assert.Equal(new ClothesShowLook(Scarf, 0, secondButton, secondButton - PieceInFrame), After(3.5));
        Assert.Equal(new Coordinates(-960, 520 - 12), After(2)?.PieceCenter);
    }

    [Fact]
    public void StartsAgainAfterEverythingWasShown()
    {
        int started = 0;
        _show.Started += () => started++;
        _show.Add([Cone], Button, Main, Scale);
        _show.Step();
        Assert.Null(After(4.5));

        _show.Add([Scarf], Button, Main, Scale);

        Assert.Equal(Scarf, _show.Step()?.Item);
        Assert.Equal(2, started);
    }

    [Fact]
    public void ScalesWithTheScreen()
    {
        _show.Add([Cone], Button, Main, scale: 3);

        Assert.Equal(Button - new Coordinates(288, 192), _show.Step()?.Position);
        Assert.Equal(new Coordinates(960, 516 - 18), After(2)?.PieceCenter);
    }

    [Fact]
    public void EachPieceStandsStillInTheMiddleFor3SecondsWithWindowsAnimationsOff()
    {
        _animations.AreOn = false;
        _show.Add([Raincoat, Scarf], Button, Main, Scale);

        ClothesShowLook still = new(Raincoat, 70, Middle, Middle - PieceInFrame);
        Assert.Equal(still, _show.Step());
        Assert.Equal(still, After(2.999));
        Assert.Equal(still with { Item = Scarf }, After(0.001));
        Assert.Null(After(3));
    }
}
