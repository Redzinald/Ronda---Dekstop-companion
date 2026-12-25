using Core.Animation;
using Core.Pet;
using Core.Tricks;

using Tests.BoneFetch;
using Tests.Hiding;
using Tests.Play;

namespace Tests.Tricks;

public class PawShakingTests
{
    private static readonly SpritePoint PawAtRest = new(15, 65);
    private static readonly SpritePoint FarAhead = new(-100, 65);

    private readonly BoneScene _scene = new();
    private readonly List<Trick> _finished = [];
    private int _taken;

    public PawShakingTests()
    {
        _scene.Performing.Finished += _finished.Add;
        _scene.PawShaking.Taken += () => _taken++;
    }

    [Theory]
    [InlineData(200, Facing.Left)]
    [InlineData(900, Facing.Right)]
    public void TurnsToTheCursorAndOffersHisPaw(int cursorX, Facing expected)
    {
        _scene.Cursor.X = cursorX;

        Ask();
        _scene.RunUntil(ClipNames.PawUp);
        Assert.Equal(expected, _scene.Turning.Facing);

        _scene.RunUntil(ClipNames.PawOfferLoop);
        Assert.Equal(PetState.DoingTrick, _scene.Pet.State);
        Assert.True(_scene.PawShaking.IsGoingOn);
    }

    [Theory]
    [InlineData(200, 29, true)]
    [InlineData(200, 31, false)]
    [InlineData(900, 29, true)]
    public void AnOpenHandIsOnTheCursorNearHisPaw(int cursorX, double away, bool shows)
    {
        OfferHisPaw(cursorX);

        PutCursorAt(PawAtRest with { X = PawAtRest.X - away });
        HandLook? hand = _scene.PawShaking.Follow();

        Assert.Equal(shows ? new HandLook(HoldsHisPaw: false, _scene.Cursor.GetPosition()!, _scene.Turning.Facing) : null, hand);
    }

    [Theory]
    [InlineData(200, 21, true)]
    [InlineData(200, 23, false)]
    [InlineData(900, 21, true)]
    public void APressWithinReachTakesHisPaw(int cursorX, double away, bool takes)
    {
        OfferHisPaw(cursorX);

        PutCursorAt(PawAtRest with { X = PawAtRest.X - away });
        _scene.PawShaking.Press();
        HandLook? hand = _scene.PawShaking.Follow();

        Assert.Equal(takes ? 1 : 0, _taken);
        Assert.Equal(takes ? TrickClips.PawHold(6) : ClipNames.PawOfferLoop, _scene.Player.CurrentClip);
        Assert.Equal(new HandLook(takes, takes ? OnScreen(PawAtRest) : _scene.Cursor.GetPosition()!, _scene.Turning.Facing), hand);
    }

    [Theory]
    [InlineData(4, 10)]
    [InlineData(-4, 2)]
    [InlineData(40, 16)]
    [InlineData(-40, 0)]
    public void HisPawFollowsTheHandWithinItsLimits(double moved, int strip)
    {
        TakeHisPaw();

        PutCursorAt(PawAtRest with { Y = PawAtRest.Y + moved });
        _scene.Run(_scene.Settings.TickInterval * 2);

        Assert.Equal(TrickClips.PawHold(strip), _scene.Player.CurrentClip);
    }

    [Fact]
    public void HisPawFollowsAtItsOwnSpeedOnEveryRefresh()
    {
        TakeHisPaw();
        PutCursorAt(PawAtRest with { Y = PawAtRest.Y + 40 });

        Refresh(TimeSpan.FromMilliseconds(20));
        Assert.Equal(TrickClips.PawHold(9), _scene.Player.CurrentClip);

        Refresh(TimeSpan.FromMilliseconds(20));
        Assert.Equal(TrickClips.PawHold(12), _scene.Player.CurrentClip);
    }

    [Fact]
    public void TheHandStaysOnHisPawWhileItMoves()
    {
        TakeHisPaw();
        PutCursorAt(PawAtRest with { Y = PawAtRest.Y + 40 });
        _scene.Run(_scene.Settings.TickInterval * 2);

        Assert.Equal(new HandLook(HoldsHisPaw: true, OnScreen(new SpritePoint(18, 77)), Facing.Left), _scene.PawShaking.Follow());
    }

    [Theory]
    [InlineData(200)]
    [InlineData(900)]
    public void ShakenHePutsItDownAndTheTrickCountsOnce(int cursorX)
    {
        TakeHisPaw(cursorX);
        Shake();

        _scene.PawShaking.LetGo();
        string before = _scene.Player.CurrentClip;
        _scene.RunUntil(() =>
        {
            before = _scene.Player.CurrentClip == ClipNames.PawDown ? before : _scene.Player.CurrentClip;
            return _scene.Player.CurrentClip == ClipNames.PawDown;
        });
        Assert.Equal(TrickClips.PawHold(6), before);
        Assert.Empty(_finished);

        _scene.RunUntil(() => _finished.Count > 0);
        Assert.Equal(ClipNames.PawDown, _scene.Player.CurrentClip);
        Assert.Equal(10, _scene.Player.CurrentFrame);
        _scene.Run(TimeSpan.FromSeconds(2));
        Assert.Equal([Trick.GivePaw], _finished);
        Assert.Single(_scene.Started, ClipNames.PawDown);
    }

    [Fact]
    public void LetGoUnshakenHeOffersItAgain()
    {
        TakeHisPaw();
        PutCursorAt(PawAtRest with { Y = PawAtRest.Y + 8 });
        _scene.Run(TimeSpan.FromSeconds(1));

        _scene.PawShaking.LetGo();
        _scene.RunUntil(ClipNames.PawOfferLoop);
        Assert.DoesNotContain(ClipNames.PawDown, _scene.Started);
        Assert.Empty(_finished);

        PutCursorAt(PawAtRest);
        _scene.PawShaking.Press();
        Assert.Equal(2, _taken);
    }

    [Fact]
    public void HisPawGoesBackSlowlyWithoutAHand()
    {
        TakeHisPaw();
        PutCursorAt(PawAtRest with { Y = PawAtRest.Y + 40 });
        _scene.Run(TimeSpan.FromSeconds(1));

        _scene.PawShaking.LetGo();
        Refresh(TimeSpan.FromMilliseconds(100));

        Assert.Equal(TrickClips.PawHold(11), _scene.Player.CurrentClip);
        Assert.Null(_scene.PawShaking.Follow());
    }

    [Theory]
    [InlineData(29, true)]
    [InlineData(-29, true)]
    [InlineData(31, false)]
    [InlineData(-31, false)]
    public void SlipsOutOfAHandThatGoesSideways(double moved, bool staysHeld)
    {
        TakeHisPaw();

        PutCursorAt(PawAtRest with { X = PawAtRest.X + moved });

        Assert.Equal(staysHeld, _scene.PawShaking.Follow() is not null);
    }

    [Fact]
    public void AfterTenSecondsWithNoHandHePutsItDownAndItStillCounts()
    {
        OfferHisPaw();

        TimeSpan waited = _scene.RunUntil(ClipNames.PawDown);
        Assert.Equal(TimeSpan.FromSeconds(10), waited);

        _scene.RunUntil(() => _finished.Count > 0);
        Assert.Equal([Trick.GivePaw], _finished);
        Assert.Equal(0, _taken);
    }

    [Fact]
    public void KeepsOfferingWhileAHandIsNear()
    {
        OfferHisPaw();
        PutCursorAt(PawAtRest);
        _scene.Run(TimeSpan.FromSeconds(30));
        Assert.True(_scene.PawShaking.IsGoingOn);

        PutCursorAt(FarAhead);
        TimeSpan waited = _scene.RunUntil(ClipNames.PawDown);

        Assert.InRange(waited, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(12));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFullscreenAppEndsItAtOnce(bool held)
    {
        if (held)
        {
            TakeHisPaw();
        }
        else
        {
            OfferHisPaw();
            _scene.RunUntil(() => _scene.Player.CurrentFrame == 5);
        }

        _scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        _scene.Hiding.Check(FetchScene.Window.CenterOf(_scene.Position));

        Assert.Null(_scene.PawShaking.Follow());
        Assert.Equal(ClipNames.PawDown, _scene.Player.CurrentClip);
        _scene.RunUntil(() => _finished.Count > 0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGrabCancelsItWithoutCounting(bool held)
    {
        if (held)
        {
            TakeHisPaw();
        }
        else
        {
            OfferHisPaw();
        }

        _scene.PickUpAndDrop();
        Assert.Null(_scene.PawShaking.Follow());
        _scene.Run(TimeSpan.FromSeconds(12));

        Assert.Empty(_finished);
        Assert.DoesNotContain(ClipNames.PawDown, _scene.Started);
        Assert.True(_scene.Performing.CanAsk);
    }

    private void Ask()
    {
        _scene.Bones.Add(_scene.Teaching.PriceOf(Trick.GivePaw));
        Assert.True(_scene.Teaching.TryTeach(Trick.GivePaw));
    }

    private void OfferHisPaw(int cursorX = 200)
    {
        _scene.Cursor.X = cursorX;
        Ask();
        _scene.RunUntil(ClipNames.PawUp);
        PutCursorAt(FarAhead);
        _scene.RunUntil(ClipNames.PawOfferLoop);
    }

    private void TakeHisPaw(int cursorX = 200)
    {
        OfferHisPaw(cursorX);
        PutCursorAt(PawAtRest);
        _scene.PawShaking.Press();
        Assert.Equal(1, _taken);
    }

    private void Shake()
    {
        foreach (double moved in new double[] { 6, -4, 6 })
        {
            PutCursorAt(PawAtRest with { Y = PawAtRest.Y + moved });
            _scene.Run(_scene.Settings.TickInterval * 2);
        }
    }

    private void Refresh(TimeSpan after)
    {
        _scene.Time.Advance(after);
        _ = _scene.PawShaking.Follow();
    }

    private void PutCursorAt(SpritePoint inHisFrame)
    {
        Coordinates at = OnScreen(inHisFrame);
        _scene.Cursor.X = at.X;
        _scene.Cursor.Y = at.Y;
    }

    private Coordinates OnScreen(SpritePoint inHisFrame)
    {
        double x = _scene.Turning.Facing.InFrame(inHisFrame.X);
        return new Coordinates(_scene.Position.X + FetchScene.Window.ToScreen(x), _scene.Position.Y + FetchScene.Window.ToScreen(inHisFrame.Y));
    }
}
