using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Rope;
using Core.Settings;

using Tests.BoneFetch;
using Tests.Play;

namespace Tests.Rope;

public class RopeTripTests
{
    private readonly BoneScene _scene = new();

    private Coordinates Mouth => Assert.IsType<Coordinates>(_scene.RopeSpot.MouthAt(_scene.Position, FetchScene.Window));

    [Fact]
    public void ThrowsTheRopeToTheSideWithMoreRoomThenPicksItUpAndOffersIt()
    {
        _scene.Cursor.X = 900;
        _scene.Cursor.Y = 950;
        int start = _scene.Position.X;
        _scene.RopeTrip.Request();

        _scene.RunUntil(() => _scene.Rope.IsOut);
        Assert.Equal(Facing.Right, _scene.Turning.Facing);
        Assert.Equal(PetState.WithRope, _scene.Pet.State);
        Assert.False(_scene.Rope.IsInHand);
        Assert.False(_scene.Rope.IsInHisMouth);

        _scene.RunUntil(() => _scene.Rope.LiesStill);
        Assert.Equal(start, _scene.Position.X);
        double landed = (_scene.Rope.MiddleX - start) / 2.0;
        Assert.InRange(landed - (96 - 20.5), 110, 135);

        _scene.RunUntil(ClipNames.RopePick);
        _scene.RunUntil(ClipNames.RopeOfferLoop);
        Assert.False(_scene.Rope.IsOut);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(130)]
    [InlineData(260)]
    public void TheThrownRopeStaysOnHisMonitor(int dogX)
    {
        SpaceWithoutTaskbar small = new(0, 0, 460, 1032);
        BoneScene scene = new(dogX, home: small, others: [new SpaceWithoutTaskbar(460, 0, 1920, 1032)]);
        scene.RopeTrip.Request();
        scene.RunUntil(() => scene.Rope.IsOut);

        while (!scene.Rope.LiesStill)
        {
            RopeLook look = Assert.IsType<RopeLook>(scene.Tug.Follow());
            Assert.All(look.Points, point => Assert.InRange(look.TopLeft.X + (point.X * 2), small.X, small.Right));
            scene.Run(scene.Settings.TickInterval);
        }

        scene.RunUntil(ClipNames.RopePick);
        scene.RunUntil(() => !scene.Rope.IsOut);
    }

    [Fact]
    public void NeverBringsTheRopeByHimself()
    {
        for (int minute = 0; minute < 120; minute++)
        {
            _scene.Meters.SetForDebugging(energy: 100, mood: 100);
            if (_scene.Pet.State == PetState.WithBone && _scene.Player.CurrentClip == ClipNames.BoneHoldLoop)
            {
                _scene.ClickOnTheBone();
            }

            _scene.Run(TimeSpan.FromMinutes(1));
            Assert.False(_scene.RopeTrip.IsOn);
        }
    }

    [Fact]
    public void AskingAgainWhileARopeIsOutDoesNothing()
    {
        _scene.RopeTrip.Request();
        _scene.RunUntil(() => _scene.Rope.IsOut);
        _scene.RopeTrip.Request();
        _scene.RunUntil(ClipNames.RopeOfferUpLoop);
        _scene.RopeTrip.Request();

        _scene.RunUntil(PetState.Idle);
        _scene.Run(TimeSpan.FromSeconds(30));

        Assert.False(_scene.RopeTrip.IsOn);
    }

    [Fact]
    public void ThrowsNothingWhenHeIsTooHungryToPlay()
    {
        BoneScene scene = new(isHungry: true);
        scene.RopeTrip.Request();

        scene.NextFrame();
        scene.Hunger.SetLastMeal(scene.Time.GetUtcNow());
        scene.Run(TimeSpan.FromSeconds(10));

        Assert.False(scene.RopeTrip.IsOn);
    }

    [Fact]
    public void ComesToTheCursorAndOffersItUpToYou()
    {
        _scene.Cursor.X = 1200;
        _scene.RopeTrip.Request();

        _scene.RunUntil(ClipNames.RopeOfferUpLoop);

        Assert.InRange(Math.Abs(Mouth.X - 1200), 0, 48 * 2);
        _scene.Cursor.Y = _scene.Position.Y + 120;
        _scene.RunUntil(ClipNames.RopeOfferLoop);
    }

    [Fact]
    public void FollowsTheCursorWhenItMovesAway()
    {
        Offer();
        _scene.Cursor.X = 300;

        _scene.RunUntil(ClipNames.RopeTrotLoop);
        _scene.RunUntil(ClipNames.RopeOfferLoop);

        Assert.InRange(Math.Abs(Mouth.X - 300), 0, 48 * 2);
    }

    [Theory]
    [InlineData(950, ClipNames.RopeOfferLoop)]
    [InlineData(500, ClipNames.RopeOfferUpLoop)]
    public void DropsItAfterThreeSecondsAndItDisappearsAfterTen(int cursorY, string offering)
    {
        _scene.Cursor.X = 900;
        _scene.Cursor.Y = cursorY;
        _scene.RopeTrip.Request();
        _scene.RunUntil(offering);
        int x = _scene.Position.X;

        TimeSpan asked = _scene.RunUntil(ClipNames.BallDrop);
        Assert.InRange(asked.TotalSeconds, 2.5, 4.2);
        Assert.True(_scene.Rope.IsOut);
        Assert.False(_scene.Rope.IsInHisMouth);

        TimeSpan lay = _scene.RunUntil(() => !_scene.Rope.IsOut);
        Assert.InRange(lay.TotalSeconds, 9.8, 10.2);
        Assert.False(_scene.RopeTrip.IsOn);
        Assert.Equal(PetState.Idle, _scene.Pet.State);
        Assert.Equal(x, _scene.Position.X);
    }

    [Fact]
    public void BitesTheOtherEndWhenYouLiftTheRopeOffTheFloor()
    {
        PressTheDroppedRope();
        _scene.Run(TimeSpan.FromSeconds(12));
        Assert.True(_scene.Rope.IsInHand);
        Assert.Equal(PetState.WithRope, _scene.Pet.State);

        _scene.Cursor.Y = _scene.Position.Y + 110;
        _scene.Run(TimeSpan.FromSeconds(0.25));

        Assert.Equal(PetState.Tugging, _scene.Pet.State);
        Assert.True(_scene.Rope.IsInHisMouth);
        Assert.True(_scene.Rope.IsInHand);
    }

    [Fact]
    public void FetchesTheDroppedRopeWhenYouTakeItAndLetGoFarAway()
    {
        PressTheDroppedRope();
        _scene.Cursor.X -= 400;
        _scene.Run(TimeSpan.FromSeconds(1));
        Assert.Equal(PetState.WithRope, _scene.Pet.State);

        _scene.GrabAndDrop.Release(_scene.Position);

        _scene.RunUntil(ClipNames.RopePick);
        _scene.RunUntil(ClipNames.RopeOfferLoop);
    }

    [Fact]
    public void AFlungRopeHitsTheScreenEdgeAndHeFetchesIt()
    {
        PressTheDroppedRope();
        _scene.Cursor.Y = 600;
        _scene.Cursor.X = 300;
        _scene.Run(TimeSpan.FromSeconds(0.5));
        SweepTo(10, 0.1, () => { });
        _scene.GrabAndDrop.Release(_scene.Position);

        while (!_scene.Rope.LiesStill)
        {
            Refresh();
            Assert.All(_scene.Rope.OnScreen, point => Assert.InRange(point.X, BoneScene.Main.X, BoneScene.Main.Right));
        }

        _scene.RunUntil(ClipNames.RopePick);
    }

    [Fact]
    public void ARopeLeftOnAnotherMonitorDisappearsAfterTenSeconds()
    {
        BoneScene scene = new(others: [BoneScene.RightMonitor]);
        scene.Cursor.X = 900;
        scene.Cursor.Y = 950;
        scene.RopeTrip.Request();
        scene.RunUntil(ClipNames.BallDrop);
        scene.RunUntil(() => scene.Rope.LiesStill);
        scene.NextFrame();
        Coordinates onRope = scene.Rope.OnScreen[5];
        scene.GrabAndDrop.Press(onRope, scene.Position, FetchScene.Window);
        scene.Cursor.X = 2500;
        scene.Cursor.Y = 700;
        scene.Run(TimeSpan.FromSeconds(1));
        scene.GrabAndDrop.Release(scene.Position);

        TimeSpan took = scene.RunUntil(() => !scene.Rope.IsOut);

        Assert.InRange(took.TotalSeconds, 10, 13);
        Assert.Equal(PetState.Idle, scene.Pet.State);
    }

    [Fact]
    public void FetchesTheDroppedRopeWhenYouMoveHimAwayFromIt()
    {
        Offer();
        _scene.RunUntil(() => _scene.Rope.LiesStill);

        _scene.PickUpAndDrop();

        _scene.RunUntil(ClipNames.RopePick);
    }

    [Fact]
    public void WaitsWithTheRopeUntilTheBoneTripIsDone()
    {
        _scene.Trip.SendNow();
        _scene.RunUntil(PetState.WithBone);
        _scene.RopeTrip.Request();

        _scene.PickUpAndDrop();
        _scene.Run(TimeSpan.FromMinutes(1));

        Assert.Equal(PetState.WithBone, _scene.Pet.State);
        Assert.False(_scene.RopeTrip.IsOn);

        _scene.ClickOnTheBone();
        _scene.RunUntil(() => _scene.RopeTrip.IsOn);
    }

    [Fact]
    public void NeverGoesForABoneWhileHeHasTheRope()
    {
        Offer();
        _scene.Trip.SendNow();

        _scene.PickUpAndDrop();
        _scene.Run(TimeSpan.FromSeconds(10));

        Assert.Equal(PetState.WithRope, _scene.Pet.State);
        Assert.False(_scene.Trip.IsOn);
    }

    [Fact]
    public void PullsTheRealCursorTowardHisMouthWhileYouHold()
    {
        TakeTheRope(pullBack: 60);
        int before = _scene.Cursor.X;

        _scene.Run(TimeSpan.FromSeconds(1));

        Assert.True(_scene.Turning.Facing.Sign() * (_scene.Cursor.X - before) < 0);
    }

    [Fact]
    public void PullsAsHardWhateverTheTick()
    {
        RondaSettings settings = new();
        double every16th = CursorPulledIn(settings with { TickInterval = settings.PaceFrame });
        double every32nd = CursorPulledIn(settings);

        Assert.True(every16th > 20);
        Assert.InRange(every32nd / every16th, 0.85, 1.15);
    }

    private static double CursorPulledIn(RondaSettings settings)
    {
        BoneScene scene = new(settings: settings with { RopeShakeChance = 0 });
        scene.Cursor.X = 900;
        scene.Cursor.Y = 950;
        scene.RopeTrip.Request();
        scene.RunUntil(ClipNames.RopeOfferLoop);
        Coordinates mouth = Assert.IsType<Coordinates>(scene.RopeSpot.MouthAt(scene.Position, FetchScene.Window));
        (scene.Cursor.X, scene.Cursor.Y) = (mouth.X, mouth.Y);
        scene.GrabAndDrop.Press(mouth, scene.Position, FetchScene.Window);
        scene.Cursor.X += scene.Turning.Facing.Sign() * 60;
        scene.RunUntil(ClipNames.TugLoop);

        double pulled = 0;
        for (TimeSpan ran = TimeSpan.Zero; ran < TimeSpan.FromSeconds(3); ran += settings.TickInterval)
        {
            int before = scene.Cursor.X;
            scene.Run(settings.TickInterval);
            pulled += Math.Abs(scene.Cursor.X - before);
            scene.Cursor.X = before;
        }

        return pulled;
    }

    [Theory]
    [InlineData("release")]
    [InlineData("escape")]
    [InlineData("lost")]
    public void FreesTheCursorAtOnceHoweverTheTugEnds(string how)
    {
        TakeTheRope(pullBack: 60);
        _scene.Run(TimeSpan.FromSeconds(0.5));

        switch (how)
        {
            case "release":
                _scene.GrabAndDrop.Release(_scene.Position);
                break;
            case "lost":
                _scene.RopeTrip.LetGo();
                break;
            default:
                _scene.Escape.Press();
                _scene.NextFrame();
                break;
        }

        Assert.False(_scene.RopeTrip.IsInHand);
        Assert.Equal(ClipNames.TugWin, _scene.Player.CurrentClip);
        Coordinates? free = _scene.Cursor.GetPosition();
        _scene.Run(TimeSpan.FromSeconds(20));
        Assert.Equal(free, _scene.Cursor.GetPosition());
        Assert.Contains(ClipNames.RopeOfferLoop, _scene.Started[_scene.Started.LastIndexOf(ClipNames.TugWin)..]);
    }

    [Fact]
    public void LosesItWhenHeHangsTooLongAndPicksItUpOnceYouLetGo()
    {
        TakeTheRope();
        _scene.Run(TimeSpan.FromSeconds(0.5));
        _scene.Cursor.Y = 400;
        _scene.RunUntil(ClipNames.TugHangLoop);
        _scene.Run(_scene.Settings.PaceFrame * (_scene.Settings.RopeHangFrames - 1));
        Assert.Equal(PetState.Tugging, _scene.Pet.State);

        _scene.Run(_scene.Settings.PaceFrame);
        Assert.Equal(PetState.Falling, _scene.Pet.State);
        Assert.True(_scene.Rope.IsInHand);
        Assert.False(_scene.Rope.IsInHisMouth);

        _scene.Land();
        _scene.Run(TimeSpan.FromSeconds(5));
        Assert.Equal(PetState.WithRope, _scene.Pet.State);
        Assert.True(_scene.Rope.IsInHand);

        _scene.GrabAndDrop.Release(_scene.Position);
        _scene.RunUntil(ClipNames.RopePick);
        _scene.RunUntil(() => !_scene.Rope.IsOut);
        Assert.InRange(Math.Abs(Mouth.X - _scene.Rope.MiddleX), 0, 6);
        _scene.RunUntil(ClipNames.RopeOfferUpLoop);
    }

    [Fact]
    public void LosesItWhenYouLiftHimAgainAndAgain()
    {
        TakeTheRope();
        int floor = _scene.Position.Y;
        for (int lift = 0; lift < 8 && _scene.Pet.State == PetState.Tugging; lift++)
        {
            _scene.Cursor.Y = floor - 300;
            _scene.Run(TimeSpan.FromSeconds(0.75));
            if (_scene.Pet.State == PetState.Tugging)
            {
                Assert.True(_scene.Tug.IsInTheAir);
                _scene.Cursor.Y = floor + 110;
                _scene.Run(TimeSpan.FromSeconds(0.5));
                Assert.False(_scene.Tug.IsInTheAir);
            }
        }

        Assert.Equal(PetState.Falling, _scene.Pet.State);
        Assert.False(_scene.Rope.IsInHisMouth);
    }

    [Fact]
    public void FallsAndPicksItUpWhenYouLetGoWhileHeHangs()
    {
        TakeTheRope();
        _scene.Run(TimeSpan.FromSeconds(0.5));
        _scene.Cursor.Y = 400;
        _scene.RunUntil(ClipNames.TugHangLoop);

        _scene.GrabAndDrop.Release(_scene.Position);

        Assert.Equal(PetState.Falling, _scene.Pet.State);
        _scene.Land();
        _scene.RunUntil(ClipNames.RopePick);
    }

    [Fact]
    public void FollowsYourHandSmoothlyWithTheRopeInHisMouth()
    {
        TakeTheRope();
        _scene.Cursor.Y = _scene.Position.Y + 110;
        Coordinates before = _scene.Position;
        SweepTo(150, 2, () =>
        {
            Assert.InRange(Math.Abs(_scene.Position.X - before.X), 0, 60);
            Assert.InRange(RopeStretch(), 0, 60);
            Assert.True(_scene.Rope.IsInHisMouth);
            before = _scene.Position;
        });
        SweepTo(1750, 2, () => Assert.InRange(RopeStretch(), 0, 60));
        SweepTo(150, 2, () => Assert.InRange(RopeStretch(), 0, 60));

        Assert.Equal(PetState.Tugging, _scene.Pet.State);
        Assert.InRange(_scene.Position.X, 150, 300);
    }

    [Fact]
    public void IsCarriedAroundInTheAirWithoutJumping()
    {
        TakeTheRope();
        _scene.Run(TimeSpan.FromSeconds(0.5));
        for (int up = 0; up < 45; up++)
        {
            Coordinates before = _scene.Position;
            _scene.Cursor.Y -= 10;
            Refresh();
            Assert.InRange(Math.Abs(_scene.Position.Y - before.Y), 0, 40);
        }

        Assert.Equal(ClipNames.TugHangLoop, _scene.Player.CurrentClip);
        SweepTo(300, 0.75, () => Assert.InRange(RopeStretch(), 0, 60));
        _scene.Run(TimeSpan.FromSeconds(0.5));
        Assert.True(_scene.Rope.IsInHisMouth);
        Assert.InRange(Math.Abs(Mouth.X - 300), 0, 10);
    }

    [Fact]
    public void TurnsAroundHisMouthWhenYouSwingHimTheOtherWayInTheAir()
    {
        TakeTheRope();
        _scene.Cursor.Y = _scene.Position.Y - 300;
        _scene.RunUntil(ClipNames.TugHangLoop);
        _scene.Run(TimeSpan.FromSeconds(0.25));

        int x = _scene.Cursor.X;
        foreach ((int to, Facing facing) in new[] { (x + 200, Facing.Right), (x, Facing.Left), (x + 200, Facing.Right) })
        {
            int before = Mouth.X;
            SweepTo(to, 0.4, () =>
            {
                Assert.InRange(Math.Abs(Mouth.X - before), 0, 30);
                Assert.InRange(RopeStretch(), 0, 60);
                before = Mouth.X;
            });
            Assert.Equal(facing, _scene.Turning.Facing);
            Assert.Equal(ClipNames.TugHangLoop, _scene.Player.CurrentClip);
        }
    }

    [Fact]
    public void KeepsFacingTheSameWayWhenYourHandOnlyWigglesInTheAir()
    {
        TakeTheRope();
        _scene.Cursor.Y = _scene.Position.Y - 300;
        _scene.RunUntil(ClipNames.TugHangLoop);
        Facing facing = _scene.Turning.Facing;
        int x = _scene.Cursor.X;
        for (int each = 0; each < 60; each++)
        {
            _scene.Cursor.X = x + (each % 2 == 0 ? 3 : -3);
            Refresh();
            Assert.Equal(facing, _scene.Turning.Facing);
        }
    }

    [Theory]
    [InlineData(260, 0.15, 260, 0.15, 5)]
    [InlineData(160, 0.08, 100, 0.25, 7)]
    public void LosesItOnTheGroundWhenYouTugHard(int pixels, double seconds, int easedBack, double easedSeconds, int mostTugs)
    {
        TakeTheRope();
        _scene.Cursor.Y = _scene.Position.Y + 110;
        _scene.Run(TimeSpan.FromSeconds(0.5));

        int tugs = 0;
        while (_scene.Pet.State == PetState.Tugging && tugs < 40)
        {
            tugs++;
            SweepTo(_scene.Cursor.X - pixels, seconds, () => { });
            _scene.Run(TimeSpan.FromSeconds(0.15));
            SweepTo(_scene.Cursor.X + easedBack, easedSeconds, () => { });
        }

        Assert.InRange(tugs, 2, mostTugs);
        Assert.Equal(PetState.WithRope, _scene.Pet.State);
        Assert.Equal(ClipNames.TugSlip, _scene.Player.CurrentClip);
        Assert.True(_scene.Rope.IsInHand);
        Assert.False(_scene.Rope.IsInHisMouth);
    }

    [Fact]
    public void QuickLiftsDoNotCountAsHardTugs()
    {
        TakeTheRope();
        int floor = _scene.Position.Y;
        for (int lift = 0; lift < 5; lift++)
        {
            _scene.Cursor.Y = floor - 300;
            _scene.Run(TimeSpan.FromSeconds(0.25));
            Assert.True(_scene.Tug.IsInTheAir);
            _scene.Cursor.Y = floor + 110;
            _scene.Run(TimeSpan.FromSeconds(0.5));
            Assert.Equal(PetState.Tugging, _scene.Pet.State);
        }
    }

    [Fact]
    public void KeepsItWhenYouDragHimAroundCalmly()
    {
        TakeTheRope();
        _scene.Cursor.Y = _scene.Position.Y + 110;
        int x = _scene.Cursor.X;
        for (int each = 0; each < 4; each++)
        {
            SweepTo(each % 2 == 0 ? x + 500 : x, 1, () => Assert.Equal(PetState.Tugging, _scene.Pet.State));
        }
    }

    [Fact]
    public void SlipsWhenYouPullWhereHeCannotFollow()
    {
        TakeTheRope();
        _scene.Cursor.Y = _scene.Position.Y + 110;
        SweepTo(-300, 2, () => { });
        _scene.Run(TimeSpan.FromSeconds(1));

        Assert.Equal(PetState.WithRope, _scene.Pet.State);
        Assert.True(_scene.Rope.IsInHand);
        Assert.False(_scene.Rope.IsInHisMouth);
    }

    [Fact]
    public void ShowsOneRopeAfterYouLetGo()
    {
        TakeTheRope(pullBack: 60);
        _scene.Run(TimeSpan.FromSeconds(0.5));
        Assert.NotNull(_scene.Tug.Follow());

        _scene.GrabAndDrop.Release(_scene.Position);

        Assert.Equal(ClipNames.TugWin, _scene.Player.CurrentClip);
        Assert.Null(_scene.Tug.Follow());
    }

    [Fact]
    public void KeepsTheRopeInHisMouthWhenYouPickHimUpByTheScruff()
    {
        Offer();
        Coordinates cursor = FetchScene.Window.CenterOf(_scene.Position);
        _scene.GrabAndDrop.Press(cursor, _scene.Position, FetchScene.Window);
        _ = _scene.GrabAndDrop.Hold(cursor with { Y = cursor.Y - 60 }, _scene.Position, BoneScene.Main, FetchScene.Window);
        _scene.Run(TimeSpan.FromSeconds(2));

        RopeLook look = Assert.IsType<RopeLook>(_scene.Tug.Follow());
        Assert.False(look.IsInHand);
        Assert.True(look.HasKnotAtBothEnds);
        SpritePoint held = look.Points[look.Points.Count / 2];
        Assert.Equal(Mouth.X, look.TopLeft.X + (held.X * 2), 1.0);
        Assert.Equal(Mouth.Y, look.TopLeft.Y + (held.Y * 2), 1.0);
        Assert.True(look.Points[0].Y > held.Y + 8);
        Assert.True(look.Points[^1].Y > held.Y + 8);
    }

    [Fact]
    public void WalksAwayFromARopeUnderHimBeforeHePicksItUp()
    {
        TakeTheRope();
        _scene.Run(TimeSpan.FromSeconds(0.5));
        _scene.Cursor.Y = 400;
        _scene.RunUntil(() => _scene.Pet.State == PetState.Falling);
        _scene.Land();
        _scene.Cursor.X = FetchScene.Window.CenterOf(_scene.Position).X;
        _scene.Run(TimeSpan.FromSeconds(2));

        _scene.GrabAndDrop.Release(_scene.Position);
        _scene.RunUntil(ClipNames.StopWalk);
        _scene.RunUntil(ClipNames.RopePick);
        _scene.RunUntil(() => !_scene.Rope.IsOut);

        Assert.InRange(Math.Abs(Mouth.X - _scene.Rope.MiddleX), 0, 6);
    }

    [Fact]
    public void NeverPullsTheCursorOffTheMonitorOrLeavesItHimself()
    {
        TakeTheRope(pullBack: 60);
        Assert.All(Enumerable.Range(0, 300), _ =>
        {
            _scene.Run(_scene.Settings.TickInterval);
            Assert.InRange(_scene.Cursor.X, 0, BoneScene.Main.Right - 1);
            Assert.InRange(_scene.Cursor.Y, 0, BoneScene.Main.Bottom - 1);
            Assert.InRange(_scene.Position.X, 0, BoneScene.Main.Right - BoneScene.Width);
        });
    }

    [Fact]
    public void AClickElsewhereOnHimStillOpensTheMenu()
    {
        Offer();

        _scene.ClickOnHisBack();

        Assert.True(_scene.Menu.IsOpen);
        Assert.Equal(PetState.WithRope, _scene.Pet.State);
    }

    private void Offer()
    {
        _scene.Cursor.X = 900;
        _scene.Cursor.Y = 950;
        _scene.RopeTrip.Request();
        _scene.RunUntil(ClipNames.RopeOfferLoop);
    }

    private void PressTheDroppedRope()
    {
        Offer();
        _scene.RunUntil(() => _scene.Rope.LiesStill);
        _scene.NextFrame();
        Coordinates onRope = _scene.Rope.OnScreen[5];
        Assert.True(_scene.RopeTrip.IsLyingUnder(onRope));
        _scene.Cursor.X = onRope.X;
        _scene.Cursor.Y = onRope.Y;
        _scene.GrabAndDrop.Press(onRope, _scene.Position, FetchScene.Window);
        Assert.True(_scene.RopeTrip.IsInHand);
    }

    private void TakeTheRope(int pullBack = 0)
    {
        Offer();
        _scene.Cursor.X = Mouth.X;
        _scene.Cursor.Y = Mouth.Y;
        _scene.GrabAndDrop.Press(Mouth, _scene.Position, FetchScene.Window);
        Assert.Equal(PetState.Tugging, _scene.Pet.State);
        _scene.Cursor.X += _scene.Turning.Facing.Sign() * pullBack;
    }

    private double RopeStretch()
    {
        return double.Hypot(_scene.Cursor.X - Mouth.X, _scene.Cursor.Y - Mouth.Y) / 2;
    }

    private void SweepTo(int x, double seconds, Action check)
    {
        int refreshes = (int)(seconds * 64);
        int from = _scene.Cursor.X;
        for (int each = 1; each <= refreshes; each++)
        {
            _scene.Cursor.X = from + ((x - from) * each / refreshes);
            Refresh();
            check();
        }
    }

    private void Refresh()
    {
        _scene.Refresh();
    }
}
