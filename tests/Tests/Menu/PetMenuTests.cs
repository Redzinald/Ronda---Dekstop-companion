using Core.Animation;
using Core.BoneFetch;
using Core.DragAndDrop;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

using static Tests.Ground.FullHdMonitor;
using static Tests.Pet.DogAtTwoTimes;

namespace Tests.Menu;

public class PetMenuTests
{
    private const int Precision = 6;

    private static readonly Coordinates WindowPosition = new(400, 400);
    private static readonly SpritePoint Scruff = new(47, 28);

    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.IdleLoop] = new(4),
        [ClipNames.PickUp] = new(2, [Scruff, Scruff], [94, 94]),
        [ClipNames.DraggedLoop] = new(3, [Scruff, Scruff, Scruff], [94, 94, 94]),
        [ClipNames.FallStart] = new(2),
        [ClipNames.FallLoop] = new(2),
    });

    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(10);
    private static readonly TimeSpan QuarterOfPopOut = TimeSpan.FromMilliseconds(45);

    private readonly FakeTimeProvider _time = new();
    private readonly PetStateMachine _pet = new();
    private readonly GrabAndDrop _grabAndDrop;
    private readonly PetMenu _menu;

    public PetMenuTests()
    {
        RondaSettings settings = new();
        ClipPlayer player = new(Clips, settings, new Random(1));
        _grabAndDrop = new GrabAndDrop(_pet, new Drag(new Turning(settings), _time, settings), new Fall(_time, settings), player, Clips, new BoneSpot(player, Clips, new Turning(settings), settings), new Core.Rope.RopeSpot(player, Clips, new Turning(settings), settings), new Core.Duck.DuckSpot(player, Clips, new Turning(settings), settings), _time, settings);
        _menu = new PetMenu(_grabAndDrop, _pet, settings);
    }

    private void Click()
    {
        _grabAndDrop.Press(new Coordinates(500, 500), WindowPosition, Window);
        _grabAndDrop.Release(WindowPosition);
    }

    private PopLook Frames(int milliseconds)
    {
        PopLook look = Look();
        for (int shown = 0; shown < milliseconds; shown += (int)Frame.TotalMilliseconds)
        {
            look = _menu.Advance(Frame);
        }

        return look;
    }

    private PopLook Look()
    {
        return _menu.Advance(TimeSpan.Zero);
    }

    private static void AssertLook(PopLook expected, PopLook actual)
    {
        Assert.Equal(expected.Scale, actual.Scale, Precision);
        Assert.Equal(expected.Opacity, actual.Opacity, Precision);
    }

    [Fact]
    public void StartsClosedAndHidden()
    {
        Assert.False(_menu.IsOpen);
        Assert.True(_menu.IsHidden);
        Assert.False(_menu.IsPopping);
    }

    [Fact]
    public void OpensOnAClickAndClosesOnTheNextOne()
    {
        Click();
        Assert.True(_menu.IsOpen);

        _time.Advance(TimeSpan.FromSeconds(1));
        Click();
        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void PopsInFromASmallSeeThroughCardIn032Seconds()
    {
        _menu.Open();
        AssertLook(new PopLook(0.2, 0), Look());
        Assert.True(_menu.IsPopping);

        Frames(310);
        Assert.True(_menu.IsPopping);

        AssertLook(new PopLook(1, 1), Frames(10));
        Assert.False(_menu.IsPopping);
    }

    [Fact]
    public void OvershootsALittleWhilePoppingIn()
    {
        _menu.Open();
        double biggest = 0;
        for (int frame = 0; frame < 32; frame++)
        {
            biggest = Math.Max(biggest, Frames(10).Scale);
        }

        Assert.InRange(biggest, 1.03, 1.1);
    }

    [Fact]
    public void FadesInFully()
    {
        _menu.Open();

        Assert.Equal(1, Frames(200).Opacity);
    }

    [Fact]
    public void PopsOutIn018SecondsAndOnlyThenIsHidden()
    {
        _menu.Open();
        Frames(320);
        _menu.Close();
        Assert.False(_menu.IsHidden);

        Frames(170);
        Assert.False(_menu.IsHidden);
        Assert.True(_menu.IsPopping);

        PopLook last = Frames(20);
        Assert.True(_menu.IsHidden);
        Assert.False(_menu.IsPopping);
        AssertLook(new PopLook(0.2, 0), last);
    }

    [Fact]
    public void PopsOutAlongThePopInBackwards()
    {
        _menu.Open();
        PopLook quarterIn = Frames(80);
        Frames(240);

        _menu.Close();
        _menu.Advance(QuarterOfPopOut);
        _menu.Advance(QuarterOfPopOut);

        AssertLook(quarterIn, _menu.Advance(QuarterOfPopOut));
    }

    [Fact]
    public void TurnsAroundFromWhereItIsWhenClosedWhilePoppingIn()
    {
        _menu.Open();
        PopLook halfway = Frames(160);

        _menu.Close();
        AssertLook(halfway, Look());

        _menu.Advance(QuarterOfPopOut);
        Assert.False(_menu.IsHidden);
        _menu.Advance(QuarterOfPopOut);
        Assert.True(_menu.IsHidden);
    }

    [Fact]
    public void TurnsAroundFromWhereItIsWhenOpenedWhilePoppingOut()
    {
        _menu.Open();
        Frames(320);
        _menu.Close();
        _menu.Advance(QuarterOfPopOut);
        PopLook halfway = _menu.Advance(QuarterOfPopOut);

        _menu.Open();
        AssertLook(halfway, Look());

        Frames(150);
        Assert.True(_menu.IsPopping);
        AssertLook(new PopLook(1, 1), Frames(10));
        Assert.False(_menu.IsPopping);
    }

    [Fact]
    public void ASlowFrameDoesNotSkipThePop()
    {
        _menu.Open();

        _menu.Advance(TimeSpan.FromMilliseconds(500));
        Frames(260);
        Assert.True(_menu.IsPopping);

        Frames(10);
        Assert.False(_menu.IsPopping);
    }

    [Fact]
    public void ClosesWhenADragStarts()
    {
        _menu.Open();

        _grabAndDrop.Press(new Coordinates(500, 500), WindowPosition, Window);
        _grabAndDrop.Hold(new Coordinates(500, 490), WindowPosition, WorkArea, Window);

        Assert.True(_grabAndDrop.IsHeld);
        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void DoesNotOpenAfterADrag()
    {
        _grabAndDrop.Press(new Coordinates(500, 500), WindowPosition, Window);
        _grabAndDrop.Hold(new Coordinates(500, 490), WindowPosition, WorkArea, Window);
        _grabAndDrop.Release(WindowPosition);

        Assert.False(_menu.IsOpen);
    }

    [Fact]
    public void TellsOnlyOnceWhenOpenedOrClosedTwice()
    {
        int opened = 0;
        int closed = 0;
        _menu.Opened += () => opened++;
        _menu.Closed += () => closed++;

        _menu.Open();
        _menu.Open();
        _menu.Close();
        _menu.Close();

        Assert.Equal(1, opened);
        Assert.Equal(1, closed);
    }

    [Fact]
    public void ClosesAtOnceWithoutPoppingOut()
    {
        int closed = 0;
        _menu.Closed += () => closed++;
        _menu.Open();
        Frames(320);

        _menu.CloseAtOnce();

        Assert.False(_menu.IsOpen);
        Assert.True(_menu.IsHidden);
        Assert.False(_menu.IsPopping);
        Assert.Equal(1, closed);
        AssertLook(new PopLook(0.2, 0), Look());
    }

    [Fact]
    public void ClosingAtOnceWhilePoppingOutEndsThePop()
    {
        _menu.Open();
        Frames(320);
        _menu.Close();
        Frames(50);

        _menu.CloseAtOnce();

        Assert.True(_menu.IsHidden);
        Assert.False(_menu.IsPopping);
    }
}
