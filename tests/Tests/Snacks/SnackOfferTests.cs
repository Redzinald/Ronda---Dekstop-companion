using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Tricks;

using Tests.BoneFetch;
using Tests.Hiding;
using Tests.Play;

namespace Tests.Snacks;

public class SnackOfferTests
{
    private readonly BoneScene _scene = new();
    private readonly List<Trick?> _eaten = [];

    public SnackOfferTests()
    {
        _scene.Snacking.Eaten += _eaten.Add;
    }

    [Fact]
    public void NoBiscuitComesWithoutARightClick()
    {
        FinishASpin();

        _scene.Run(TimeSpan.FromSeconds(30));

        Assert.False(_scene.SnackOffer.IsOpen);
        Assert.DoesNotContain(ClipNames.SnackSit, _scene.Started);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheTreatKnowsItsTrickFromARightClickOrTheSnacksTile(bool rightClick)
    {
        FinishASpin();

        if (rightClick)
        {
            _scene.RightClicks.Press();
        }
        else
        {
            _scene.Snacking.Request();
        }

        Assert.False(_scene.SnackOffer.IsOpen);
        EatIt();
        Assert.Equal([Trick.Spin], _eaten);
    }

    [Theory]
    [InlineData("given")]
    [InlineData("time")]
    [InlineData("grab")]
    [InlineData("fullscreen")]
    public void RightClicksAreCaughtOnlyWhileTheOfferIsOpen(string closedBy)
    {
        Assert.False(_scene.RightClicks.AreCaught);
        FinishASpin();
        Assert.True(_scene.RightClicks.AreCaught);

        switch (closedBy)
        {
            case "given":
                _scene.RightClicks.Press();
                break;
            case "time":
                _scene.Run(_scene.Settings.SnackOfferFor);
                break;
            case "grab":
                _scene.Pet.Handle(PetEvent.DragStarted);
                break;
            case "fullscreen":
                PlayFullscreen();
                break;
        }

        Assert.False(_scene.RightClicks.AreCaught);
    }

    [Fact]
    public void ARightClickWithoutAnOfferDoesNothing()
    {
        _scene.SnackOffer.Accept();

        Assert.False(_scene.Snacking.IsAsked);
    }

    [Fact]
    public void ASnackAfterTheOfferClosedIsNotTheTricksTreat()
    {
        FinishASpin();
        _scene.Run(_scene.Settings.SnackOfferFor);

        _scene.Snacking.Request();
        EatIt();

        Assert.Equal([null], _eaten);
    }

    [Fact]
    public void ClosesAfterTenSeconds()
    {
        FinishASpin();

        _scene.Run(TimeSpan.FromSeconds(9.9));
        Assert.True(_scene.SnackOffer.IsOpen);

        _scene.Run(_scene.Settings.TickInterval);
        Assert.False(_scene.SnackOffer.IsOpen);
        Assert.Equal(20, Frame());
    }

    [Fact]
    public void ClosesWhenAnotherTrickIsAsked()
    {
        FinishASpin();

        _scene.Performing.Request(Trick.Spin);

        Assert.False(_scene.SnackOffer.IsOpen);
        Assert.Equal(20, Frame());
    }

    [Theory]
    [InlineData(PetEvent.WanderDue, true)]
    [InlineData(PetEvent.TrickStarted, true)]
    [InlineData(PetEvent.BowlFound, true)]
    [InlineData(PetEvent.PettingStarted, false)]
    [InlineData(PetEvent.RestStarted, false)]
    [InlineData(PetEvent.FoodServed, false)]
    public void StaysOpenOnlyWhileHeCouldStillHaveIt(PetEvent starts, bool staysOpen)
    {
        FinishASpin();

        _scene.Pet.Handle(starts);

        Assert.Equal(staysOpen, _scene.SnackOffer.IsOpen);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AGrabOrAFullscreenAppTakesTheHintAwayAtOnce(bool isGrab)
    {
        FinishASpin();

        if (isGrab)
        {
            _scene.Pet.Handle(PetEvent.DragStarted);
        }
        else
        {
            PlayFullscreen();
        }

        Assert.False(_scene.SnackOffer.IsOpen);
        Assert.Null(Frame());
    }

    [Fact]
    public void NoOfferWhileAFullscreenAppIsOn()
    {
        PlayFullscreen();

        FinishASpin(isOffered: false);
    }

    [Fact]
    public void TheHintIsGoneOnceTheBiscuitIsOut()
    {
        FinishASpin();
        _scene.SnackOffer.Accept();
        Assert.Equal(20, Frame());

        _scene.Biscuit.TakeOut();

        Assert.Null(Frame());
    }

    [Fact]
    public void TheHintComesInStandsStillAndLoopsFromItsStartOnHim()
    {
        FinishASpin();

        Assert.Equal(0, Frame());
        Advance(3.5 / 16);
        Assert.Equal(3, Frame(isOnHim: true));
        Advance(1);
        Assert.Equal(4, Frame());

        Assert.Equal(4, Frame(isOnHim: true));
        Advance(15.5 / 8);
        Assert.Equal(19, Frame(isOnHim: true));
        Advance(1.0 / 8);
        Assert.Equal(4, Frame(isOnHim: true));
        Advance(3.0 / 8);
        Assert.Equal(7, Frame(isOnHim: true));

        Assert.Equal(4, Frame());
        Assert.Equal(4, Frame(isOnHim: true));
    }

    [Fact]
    public void TheHintPlaysItsEndWhenItCloses()
    {
        FinishASpin();
        Advance(1);
        _scene.SnackOffer.Accept();

        Assert.Equal(20, Frame());
        Advance(2.5 / 16);
        Assert.Equal(22, Frame());
        Advance(1.0 / 16);
        Assert.Null(Frame());
    }

    [Fact]
    public void TheCrashWaitsForTheOffer()
    {
        FinishASpin();
        _scene.Meters.SetForDebugging(energy: 0, mood: 100);

        _scene.Run(TimeSpan.FromSeconds(9));
        Assert.Equal(PetState.Idle, _scene.Pet.State);

        _scene.RunUntil(PetState.Resting);
        Assert.False(_scene.SnackOffer.IsOpen);
    }

    [Fact]
    public void TheCrashWaitsForTheTreat()
    {
        FinishASpin();
        _scene.Meters.SetForDebugging(energy: 0, mood: 100);

        _scene.SnackOffer.Accept();
        EatIt();
        Assert.DoesNotContain(ClipNames.LieDown, _scene.Started);

        _scene.RunUntil(PetState.Resting);
        Assert.Equal([Trick.Spin], _eaten);
    }

    private void FinishASpin(bool isOffered = true)
    {
        _scene.Bones.Add(_scene.Teaching.PriceOf(Trick.Spin));
        Assert.True(_scene.Teaching.TryTeach(Trick.Spin));
        _scene.RunUntil(ClipNames.HappyBarkOnce);
        _scene.RunUntil(PetState.Idle);
        _scene.Run(_scene.Settings.SnackOfferFor);

        bool isFinished = false;
        _scene.Performing.Finished += _ => isFinished = true;
        _scene.Performing.Request(Trick.Spin);
        _scene.RunUntil(() => isFinished);
        Assert.Equal(isOffered, _scene.SnackOffer.IsOpen);
        Assert.Equal(PetState.Idle, _scene.Pet.State);
    }

    private void EatIt()
    {
        _scene.RunUntil(ClipNames.SnackSit);
        double x = _scene.Turning.Facing.InFrame(14.8);
        _scene.Cursor.X = _scene.Position.X + FetchScene.Window.ToScreen(x);
        _scene.Cursor.Y = _scene.Position.Y + FetchScene.Window.ToScreen(50.6);
        _scene.RunUntil(() => _eaten.Count == 1);
    }

    private void PlayFullscreen()
    {
        _scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        _scene.Hiding.Check(FetchScene.Window.CenterOf(_scene.Position));
    }

    private int? Frame(bool isOnHim = false)
    {
        return _scene.SnackOffer.Follow(isOnHim);
    }

    private void Advance(double seconds)
    {
        _scene.Time.Advance(TimeSpan.FromSeconds(seconds));
    }
}
