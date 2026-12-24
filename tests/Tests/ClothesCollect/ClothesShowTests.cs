using Core.Clothes;
using Core.ClothesCollect;
using Core.Ground;
using Core.Pet;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

using Tests.Ground;
using Tests.Menu.Scene;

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
    private readonly ClothesShow _show;

    public ClothesShowTests()
    {
        _show = new ClothesShow(_animations, _time, new RondaSettings());
    }

    private ClothesShowLook? After(double seconds)
    {
        _time.Advance(TimeSpan.FromSeconds(seconds));
        return _show.Step();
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
