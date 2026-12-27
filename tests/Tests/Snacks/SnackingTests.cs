using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Snacks;
using Core.Tricks;

using Tests.BoneFetch;
using Tests.Hiding;
using Tests.Play;

namespace Tests.Snacks;

public class SnackingTests
{
    private static readonly SpritePoint FarAhead = new(-100, 40);
    private static readonly SpritePoint BehindHim = new(70, 40);
    private static readonly SpritePoint AtHisMouth = new(14.8, 50.6);

    private readonly BoneScene _scene = new();
    private readonly List<Trick?> _eaten = [];

    public SnackingTests()
    {
        _scene.Snacking.Eaten += _eaten.Add;
    }

    [Theory]
    [InlineData(200, Facing.Left)]
    [InlineData(900, Facing.Right)]
    public void SitsDownFacingTheCursorWithTheBiscuitOnIt(int cursorX, Facing expected)
    {
        _scene.Cursor.X = cursorX;
        _scene.Cursor.Y = OnScreen(FarAhead).Y;
        _scene.Snacking.Request();
        Assert.False(_scene.Biscuit.IsOut);

        _scene.RunUntil(ClipNames.SnackSit);
        Assert.Equal(0, _scene.Player.CurrentFrame);
        Assert.True(_scene.Biscuit.IsOut);
        Assert.Equal(expected, _scene.Turning.Facing);
        Assert.Equal(PetState.Snacking, _scene.Pet.State);

        _scene.RunUntil(SnackClips.Look(3));
        Assert.Equal([ClipNames.SnackSit, SnackClips.Look(3)], _scene.Started[^2..]);
    }

    [Fact]
    public void LooksBackFirstWhenHeLooksAtYou()
    {
        _scene.Player.Play(ClipNames.LookLoop, ClipNames.LookLoop);

        _scene.Snacking.Request();
        _scene.RunUntil(ClipNames.SnackSit);

        Assert.Equal(ClipNames.LookBack, _scene.Started[^2]);
    }

    [Fact]
    public void HisHeadFollowsOneStripEveryOtherTickAndKeepsTheFrame()
    {
        WaitForTheBiscuit(FarAhead);
        _scene.RunUntil(() => _scene.Player.CurrentFrame == 5);
        PutCursorAt(new SpritePoint(10, -80));

        for (int strip = 4; strip <= 6; strip++)
        {
            _scene.Run(_scene.Settings.TickInterval);
            Assert.Equal(SnackClips.Look(strip), _scene.Player.CurrentClip);

            _scene.Run(_scene.Settings.PaceFrame - _scene.Settings.TickInterval);
            Assert.Equal(SnackClips.Look(strip), _scene.Player.CurrentClip);
        }

        Assert.InRange(_scene.Player.CurrentFrame, 6, 7);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(900)]
    public void TakesItCrunchesItAndLicksUpTheCrumbs(int cursorX)
    {
        _scene.Cursor.X = cursorX;
        WaitForTheBiscuit();
        PutCursorAt(FarAhead);
        _scene.Run(TimeSpan.FromSeconds(0.5));

        PutCursorAt(AtHisMouth);
        _scene.RunUntil(ClipNames.SnackCrunch);
        Assert.Equal([null], _eaten);
        Assert.False(_scene.Biscuit.IsOut);

        _scene.RunUntil(PetState.Idle);
        Assert.Equal([SnackClips.Take(3), ClipNames.SnackCrunch, ClipNames.SnackCrumbs], _scene.Started[^3..]);
        Assert.Single(_eaten);
    }

    [Theory]
    [InlineData(12, true)]
    [InlineData(17, false)]
    public void TakesItOnlyWithinReach(double away, bool taken)
    {
        WaitForTheBiscuit(FarAhead);

        PutCursorAt(new SpritePoint(AtHisMouth.X - away, AtHisMouth.Y));
        _scene.Run(TimeSpan.FromSeconds(2));

        Assert.Equal(taken, _eaten.Count == 1);
    }

    [Fact]
    public void TheBiscuitSlidesIntoHisMouthAndCountsOnTheTakenFrame()
    {
        WaitForTheBiscuit(FarAhead);
        PutCursorAt(new SpritePoint(6.8, 50.6));
        _scene.RunUntil(SnackClips.Take(3));
        Coordinates cursor = _scene.Cursor.GetPosition()!;
        Coordinates mouth = OnScreen(AtHisMouth);
        Assert.Equal(cursor, _scene.Biscuit.Follow());

        _scene.Cursor.X = 1500;
        _scene.Run(_scene.Settings.PaceFrame);
        Assert.InRange(_scene.Biscuit.Follow().X, cursor.X + 1, mouth.X - 1);
        Assert.True(_scene.Biscuit.IsOut);
        Assert.Empty(_eaten);

        _scene.Run(_scene.Settings.PaceFrame);
        Assert.Equal(2, _scene.Player.CurrentFrame);
        Assert.False(_scene.Biscuit.IsOut);
        Assert.Single(_eaten);
    }

    [Fact]
    public void TurnsRoundOnceTheBiscuitHasBeenBehindHimForAMoment()
    {
        WaitForTheBiscuit(FarAhead);
        Assert.Equal(Facing.Left, _scene.Turning.Facing);

        PutCursorAt(BehindHim);
        _scene.Run(TimeSpan.FromSeconds(0.25));
        Assert.DoesNotContain(ClipNames.SnackTurn, _scene.Started);

        _scene.RunUntil(() => _scene.Player.CurrentClip == ClipNames.SnackTurn && _scene.Player.CurrentFrame == 12);
        Assert.Equal(Facing.Left, _scene.Turning.Facing);

        _scene.RunUntil(() => _scene.Player.CurrentClip != ClipNames.SnackTurn);
        Assert.Equal(Facing.Right, _scene.Turning.Facing);
        _scene.Run(TimeSpan.FromSeconds(3));
        Assert.Equal(1, _scene.Started.Count(clip => clip == ClipNames.SnackTurn));
    }

    [Theory]
    [InlineData("click")]
    [InlineData("time")]
    [InlineData("fullscreen")]
    public void PutsItBackWithHisHeadLevelFirst(string reason)
    {
        WaitForTheBiscuit(new SpritePoint(10, -80));
        _scene.Run(TimeSpan.FromSeconds(1));
        Assert.NotEqual(SnackClips.Look(3), _scene.Player.CurrentClip);

        switch (reason)
        {
            case "click":
                _scene.Biscuit.Press();
                _scene.Biscuit.Release();
                break;
            case "time":
                _scene.Run(TimeSpan.FromSeconds(27));
                Assert.True(_scene.Biscuit.IsOut);
                Assert.InRange(_scene.RunUntil(() => !_scene.Biscuit.IsOut), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2));
                break;
            case "fullscreen":
                _scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
                _scene.Hiding.Check(FetchScene.Window.CenterOf(_scene.Position));
                _scene.Run(_scene.Settings.TickInterval);
                break;
        }

        Assert.False(_scene.Biscuit.IsOut);
        string before = _scene.Player.CurrentClip;
        for (int i = 0; i < 100 && _scene.Player.CurrentClip != ClipNames.SnackUp; i++)
        {
            before = _scene.Player.CurrentClip;
            _scene.Run(_scene.Settings.TickInterval);
        }

        Assert.Equal(SnackClips.Look(3), before);
        _scene.RunUntil(PetState.Idle);
        Assert.Equal(ClipNames.SnackUp, _scene.Started[^1]);
        Assert.Empty(_eaten);
    }

    [Fact]
    public void AClickWhileHeSitsDownGetsHimUpAgain()
    {
        _scene.Snacking.Request();
        _scene.RunUntil(ClipNames.SnackSit);

        _scene.Biscuit.Press();
        _scene.Biscuit.Release();
        Assert.False(_scene.Biscuit.IsOut);
        _scene.RunUntil(PetState.Idle);

        Assert.Equal([ClipNames.SnackSit, ClipNames.SnackUp], _scene.Started[^2..]);
    }

    [Fact]
    public void AClickWhileHeTurnsLeavesHimFacingTheOtherWay()
    {
        WaitForTheBiscuit(FarAhead);
        PutCursorAt(BehindHim);
        _scene.RunUntil(ClipNames.SnackTurn);

        _scene.Biscuit.Press();
        _scene.Biscuit.Release();
        _scene.RunUntil(PetState.Idle);

        Assert.Equal([ClipNames.SnackTurn, ClipNames.SnackUp], _scene.Started[^2..]);
        Assert.Equal(Facing.Right, _scene.Turning.Facing);
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    public void DraggingItWithTheButtonDownKeepsIt(int moved, bool stays)
    {
        WaitForTheBiscuit(FarAhead);

        _scene.Biscuit.Press();
        _scene.Cursor.Y -= moved;
        _scene.Run(_scene.Settings.TickInterval);
        _scene.Cursor.Y += moved;
        _scene.Biscuit.Release();

        Assert.Equal(stays, _scene.Biscuit.IsOut);
    }

    [Fact]
    public void AGrabWhileWaitingTakesItAwayAtOnce()
    {
        WaitForTheBiscuit(FarAhead);

        _scene.PickUpAndDrop();
        _scene.Run(TimeSpan.FromSeconds(5));

        Assert.False(_scene.Biscuit.IsOut);
        Assert.Empty(_eaten);
        Assert.Equal(PetState.Idle, _scene.Pet.State);
        Assert.Equal(1, _scene.Started.Count(clip => clip == ClipNames.SnackSit));
    }

    [Fact]
    public void AGrabWhileEatingOnlyStopsTheClips()
    {
        WaitForTheBiscuit();
        PutCursorAt(AtHisMouth);
        _scene.RunUntil(ClipNames.SnackCrunch);

        _scene.PickUpAndDrop();
        _scene.Run(TimeSpan.FromSeconds(5));

        Assert.Single(_eaten);
        Assert.DoesNotContain(ClipNames.SnackCrumbs, _scene.Started);
        Assert.Equal(PetState.Idle, _scene.Pet.State);
    }

    [Fact]
    public void ASnackAskedForBeforeATrickEndsIsItsTreat()
    {
        _scene.Bones.Add(_scene.Teaching.PriceOf(Trick.Spin));
        Assert.True(_scene.Teaching.TryTeach(Trick.Spin));
        _scene.Snacking.Request();
        _scene.RunUntil(ClipNames.SnackSit);
        PutCursorAt(AtHisMouth);
        _scene.RunUntil(ClipNames.SnackCrumbs);
        Assert.Equal([ClipNames.HappySpin, ClipNames.SnackSit], _scene.Started.Where(clip => clip is ClipNames.HappySpin or ClipNames.SnackSit));
        Assert.Equal([Trick.Spin], _eaten);
        Assert.False(_scene.SnackOffer.IsOpen);

        _scene.RunUntil(PetState.Idle);
        WaitForTheBiscuit(AtHisMouth);
        _scene.RunUntil(() => _eaten.Count == 2);

        Assert.Null(_eaten[1]);
    }

    [Fact]
    public void NoTreatWhileAFullscreenAppIsOn()
    {
        _scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        _scene.Hiding.Check(FetchScene.Window.CenterOf(_scene.Position));

        _scene.Snacking.Request();
        _scene.Run(TimeSpan.FromSeconds(5));

        Assert.False(_scene.Snacking.IsAsked);
        Assert.DoesNotContain(ClipNames.SnackSit, _scene.Started);
    }

    [Fact]
    public void ABiscuitCarriedOntoAFullscreenAppGoesBack()
    {
        WaitForTheBiscuit(FarAhead);
        _scene.Foreground.Monitors = [new MonitorBounds(1920, 0, 3840, 1080)];
        _scene.Foreground.PlayFullscreen(new MonitorBounds(1920, 0, 3840, 1080));
        _scene.Hiding.Check(FetchScene.Window.CenterOf(_scene.Position));
        _scene.Run(_scene.Settings.TickInterval);
        Assert.True(_scene.Biscuit.IsOut);

        _scene.Cursor.X = 2500;
        _scene.Run(_scene.Settings.TickInterval);

        Assert.False(_scene.Biscuit.IsOut);
    }

    [Fact]
    public void PutsHisEmptyBowlDownForASnack()
    {
        _scene.Hunger.SetLastMeal(_scene.Time.GetUtcNow() - _scene.Settings.FoodEmptyAfter);
        _scene.User.Change(_scene.User.Value with { WalksAround = true });
        _scene.RunUntil(PetState.WithBowl);

        _scene.Snacking.Request();

        _scene.RunUntil(ClipNames.SnackSit);
    }

    [Fact]
    public void ASnackLeavesTheStockOnceHeHasIt()
    {
        int before = _scene.Snacks.Count;
        WaitForTheBiscuit(FarAhead);
        Assert.Equal(before, _scene.Snacks.Count);

        PutCursorAt(AtHisMouth);
        _scene.RunUntil(PetState.Idle);

        Assert.Equal(before - 1, _scene.Snacks.Count);
        Assert.Equal(before - 1, _scene.Store.Saved.Snacks);
    }

    [Fact]
    public void PuttingItBackCostsNothing()
    {
        int before = _scene.Snacks.Count;
        WaitForTheBiscuit(FarAhead);

        _scene.Biscuit.Press();
        _scene.Biscuit.Release();
        _scene.RunUntil(PetState.Idle);

        Assert.Equal(before, _scene.Snacks.Count);
        Assert.Equal(before, _scene.Store.Saved.Snacks);
    }

    [Fact]
    public void WithNoSnacksLeftThereIsNoneToAskForAndNoOfferAfterATrick()
    {
        while (!_scene.Snacks.IsEmpty)
        {
            _scene.Snacks.TakeOne();
        }

        _scene.Snacking.Request();
        Assert.False(_scene.Snacking.IsAsked);

        List<Trick> finished = [];
        _scene.Performing.Finished += finished.Add;
        _scene.Bones.Add(_scene.Teaching.PriceOf(Trick.Spin));
        Assert.True(_scene.Teaching.TryTeach(Trick.Spin));
        _scene.RunUntil(ClipNames.HappySpin);
        _scene.RunUntil(PetState.Idle);
        Assert.False(_scene.SnackOffer.IsOpen);
        _scene.SnackOffer.Accept();
        _scene.Run(TimeSpan.FromSeconds(5));

        Assert.Equal([Trick.Spin], finished);
        Assert.DoesNotContain(ClipNames.SnackSit, _scene.Started);
        Assert.Empty(_eaten);
    }

    private void WaitForTheBiscuit(SpritePoint? at = null)
    {
        _scene.Snacking.Request();
        _scene.RunUntil(ClipNames.SnackSit);
        if (at is not null)
        {
            PutCursorAt(at);
        }

        _scene.RunUntil(() => _scene.Player.CurrentClip != ClipNames.SnackSit);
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
