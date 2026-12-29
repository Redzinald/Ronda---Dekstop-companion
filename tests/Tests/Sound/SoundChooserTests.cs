using Core.Animation;
using Core.Hiding;
using Core.Rulebook;
using Core.Settings;
using Core.Sound;

using Microsoft.Extensions.Time.Testing;

using Tests.Hiding;
using Tests.Rest;
using Tests.Settings;

namespace Tests.Sound;

public class SoundChooserTests
{
    private static readonly SoundCatalog Sounds = new(
        new Dictionary<string, IReadOnlyList<string>>
        {
            ["yip"] = ["yip_1.wav", "yip_2.wav", "yip_3.wav"],
            ["land"] = ["land_1.wav"],
            ["sniff"] = ["sniff_1.wav"],
            ["crunch"] = ["crunch_1.wav"],
            ["step"] = ["step_1.wav"],
            ["chew"] = ["chew_1.wav"],
            [SoundNames.SadWhine] = ["sad_whine_1.wav"],
            [SoundNames.Paper] = ["paper_1.wav"],
            [SoundNames.Bounce] = ["bounce_1.wav"],
            [SoundNames.CollectFly] = ["collect_fly_1.wav", "collect_fly_2.wav"],
            [SoundNames.CollectBone] = ["collect_bone_1.wav"],
            [SoundNames.CollectClothes] = ["collect_clothes_1.wav"],
            [SoundNames.BookBite] = ["book_bite_1.wav", "book_bite_2.wav", "book_bite_3.wav"],
            [SoundNames.Whine] = ["whine_1.wav"],
            [SoundNames.Bark] = ["bark_1.wav", "bark_2.wav", "bark_3.wav"],
        },
        new Dictionary<string, IReadOnlyList<SoundCue>>
        {
            [ClipNames.PickUp] = [new SoundCue(0, "yip")],
            [ClipNames.Land] = [new SoundCue(0, "land")],
            [ClipNames.BallDrop] = [new SoundCue(4, SoundNames.Bounce)],
            [ClipNames.BoneToss] = [new SoundCue(0, "sniff")],
            [ClipNames.OfferLoop] = [new SoundCue(0, "sniff")],
            [ClipNames.BowlAskPaw] = [new SoundCue(0, "sniff")],
            [ClipNames.BoneChewLoop] = [new SoundCue(1, "crunch", QuietEverySec: 20), new SoundCue(5, "crunch")],
            [ClipNames.WalkLoop] = [new SoundCue(0, "step")],
            [ClipNames.StopWalk] = [new SoundCue(4, "step")],
            [ClipNames.EatLoop] = [new SoundCue(2, "chew")],
            [ClipNames.SnackCrunch] = [new SoundCue(20, "chew"), new SoundCue(32, "chew", Loudness: 0.6)],
            [ClipNames.Yawn] = [new SoundCue(1, "step", EverySec: 300)],
            ["head_tilt"] = [new SoundCue(1, "sniff", Chance: 0)],
        });

    private readonly FakeTimeProvider _time = new();
    private readonly CurrentUserSettings _user = new(new FakeSettingsStore());
    private readonly FakeForegroundApp _foreground = new();
    private readonly FakeIdleMonitor _idle;
    private readonly SoundChooser _chooser;
    private SoundMoment _now = new();

    public SoundChooserTests()
    {
        RondaSettings settings = new();
        _idle = new FakeIdleMonitor(_time);
        _chooser = new SoundChooser(Sounds, settings, _user, new QuietTimes(_user, new FullscreenFinder(_foreground, settings, _time), new FakeMicrophone(), settings, _time), _idle, _time, new Random(1));
    }

    private SoundToPlay? Play(string clip, int frame)
    {
        return _chooser.ForFrame(clip, frame, _now);
    }

    private SoundToPlay? PlayAfter(double seconds, string clip, int frame)
    {
        _time.Advance(TimeSpan.FromSeconds(seconds));
        _idle.Input();
        return Play(clip, frame);
    }

    [Fact]
    public void PlaysTheCueOnlyOnItsFrame()
    {
        Assert.StartsWith("yip_", Play(ClipNames.PickUp, 0)!.File);
        Assert.Null(Play(ClipNames.PickUp, 1));
        Assert.Null(Play(ClipNames.IdleLoop, 0));
    }

    [Fact]
    public void PlaysAtHalfVolumeByDefaultWithASmallPitchChange()
    {
        for (int i = 0; i < 100; i++)
        {
            SoundToPlay sound = Play(ClipNames.Land, 0)!;
            _time.Advance(TimeSpan.FromSeconds(1));

            Assert.Equal(0.5, sound.Volume);
            Assert.InRange(sound.Pitch, 0.95, 1.05);
        }
    }

    [Theory]
    [InlineData(ClipNames.BoneToss)]
    [InlineData(ClipNames.OfferLoop)]
    [InlineData(ClipNames.BowlAskPaw)]
    public void WaitsForYouInSilenceWhileNobodyUsesThePc(string clip)
    {
        Assert.NotNull(Play(clip, 0));

        _time.Advance(TimeSpan.FromMinutes(3));
        Assert.Null(Play(clip, 0));
        Assert.NotNull(Play(ClipNames.Land, 0));

        _idle.Input();
        Assert.NotNull(Play(clip, 0));
    }

    [Fact]
    public void NeverPicksTheSameVersionTwiceInARow()
    {
        string previous = Play(ClipNames.PickUp, 0)!.File;
        for (int i = 0; i < 50; i++)
        {
            _time.Advance(TimeSpan.FromSeconds(3));
            string next = Play(ClipNames.PickUp, 0)!.File;

            Assert.NotEqual(previous, next);
            previous = next;
        }
    }

    [Fact]
    public void WaitsForTheCooldownBeforePlayingItAgain()
    {
        Assert.NotNull(Play(ClipNames.PickUp, 0));

        _time.Advance(TimeSpan.FromSeconds(2));
        Assert.Null(Play(ClipNames.PickUp, 0));

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.NotNull(Play(ClipNames.PickUp, 0));
    }

    [Fact]
    public void SkipsACueWhenItsChanceSaysNo()
    {
        Assert.Null(Play("head_tilt", 1));
    }

    [Fact]
    public void WhinesOnceWhenHeldLongEnough()
    {
        Play(ClipNames.PickUp, 0);

        _time.Advance(TimeSpan.FromSeconds(5.9));
        Assert.Null(Play(ClipNames.DraggedLoop, 0));

        _time.Advance(TimeSpan.FromSeconds(0.2));
        Assert.Equal("whine_1.wav", Play(ClipNames.DraggedLoop, 1)!.File);

        _time.Advance(TimeSpan.FromSeconds(20));
        Assert.Null(Play(ClipNames.DraggedLoop, 2));
    }

    [Fact]
    public void WhinesAgainOnTheNextHold()
    {
        Play(ClipNames.PickUp, 0);
        _time.Advance(TimeSpan.FromSeconds(20));
        Assert.NotNull(Play(ClipNames.DraggedLoop, 0));

        Play(ClipNames.Regrab, 0);
        _time.Advance(TimeSpan.FromSeconds(11));
        Assert.Equal("whine_1.wav", Play(ClipNames.DraggedBlink, 0)!.File);
    }

    [Fact]
    public void WhinesOnceTheCooldownEndsWhenGrabbedAgainSoon()
    {
        Play(ClipNames.PickUp, 0);
        _time.Advance(TimeSpan.FromSeconds(6));
        Assert.NotNull(Play(ClipNames.DraggedLoop, 0));

        _time.Advance(TimeSpan.FromSeconds(1));
        Play(ClipNames.PickUp, 0);
        _time.Advance(TimeSpan.FromSeconds(6));
        Assert.Null(Play(ClipNames.DraggedLoop, 0));

        _time.Advance(TimeSpan.FromSeconds(3));
        Assert.Equal("whine_1.wav", Play(ClipNames.DraggedLoop, 1)!.File);
    }

    [Fact]
    public void PlaysNothingWhenMuted()
    {
        _user.Change(_user.Value with { IsMuted = true });

        Assert.Null(Play(ClipNames.PickUp, 0));
        Assert.Null(_chooser.TestBark());
        Assert.False(_chooser.CanPlay);
    }

    [Fact]
    public void KeepsQuietWhileAFullscreenAppIsInFrontButStillPlaysTheTestBark()
    {
        _foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);

        Assert.Null(Play(ClipNames.PickUp, 0));
        Assert.NotNull(_chooser.TestBark());
    }

    [Fact]
    public void PlaysASoundWithItsOwnLoudnessQuieter()
    {
        RondaSettings settings = new() { SoundLoudness = new Dictionary<string, double> { ["land"] = 0.6 } };
        SoundChooser chooser = new(Sounds, settings, _user, new QuietTimes(_user, new FullscreenFinder(_foreground, settings, _time), new FakeMicrophone(), settings, _time), _idle, _time, new Random(1));

        Assert.Equal(0.3, chooser.ForFrame(ClipNames.Land, 0, _now)!.Volume, 6);
        Assert.Equal(0.5, chooser.ForFrame(ClipNames.PickUp, 0, _now)!.Volume, 6);
    }

    [Theory]
    [InlineData(80, 0.8)]
    [InlineData(100, 1.0)]
    [InlineData(5, 0.05)]
    [InlineData(150, 1.0)]
    public void PlaysAtTheUsersVolume(int volume, double expected)
    {
        _user.Change(_user.Value with { Volume = volume });

        Assert.Equal(expected, Play(ClipNames.Land, 0)!.Volume, 6);
        Assert.Equal(expected, _chooser.TestBark()!.Volume, 6);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void PlaysNothingAtZeroVolume(int volume)
    {
        _user.Change(_user.Value with { Volume = volume });

        Assert.Null(Play(ClipNames.PickUp, 0));
        Assert.Null(_chooser.TestBark());
        Assert.False(_chooser.CanPlay);
    }

    [Fact]
    public void TestBarkIsARandomBarkEveryTime()
    {
        string? last = null;
        for (int i = 0; i < 30; i++)
        {
            SoundToPlay bark = _chooser.TestBark()!;

            Assert.StartsWith("bark_", bark.File);
            Assert.NotEqual(last, bark.File);
            Assert.InRange(bark.Pitch, 0.95, 1.05);
            last = bark.File;
        }
    }

    [Fact]
    public void ACuesLoudnessTimesTheVolume()
    {
        Assert.Equal(0.5, Play(ClipNames.SnackCrunch, 20)!.Volume, 6);
        Assert.Equal(0.3, Play(ClipNames.SnackCrunch, 32)!.Volume, 6);
    }

    [Fact]
    public void ACueWithEverySecWaitsButItsSoundPlaysElsewhere()
    {
        _now = new SoundMoment { StepsAreHeard = true };
        Assert.NotNull(Play(ClipNames.Yawn, 1));

        Assert.Null(PlayAfter(299, ClipNames.Yawn, 1));
        Assert.NotNull(Play(ClipNames.WalkLoop, 0));
        Assert.NotNull(PlayAfter(1, ClipNames.Yawn, 1));
    }

    [Fact]
    public void WaitingQuietlyOnlyCuesWithQuietEverySecPlayAndNotTooOften()
    {
        Assert.NotNull(Play(ClipNames.BoneChewLoop, 1));
        Assert.NotNull(PlayAfter(1, ClipNames.BoneChewLoop, 1));
        Assert.NotNull(Play(ClipNames.BoneChewLoop, 5));

        _now = new SoundMoment { WaitsQuietly = true };

        Assert.Null(Play(ClipNames.BoneChewLoop, 5));
        Assert.Null(Play(ClipNames.BowlAskPaw, 0));
        Assert.Null(Play(ClipNames.OfferLoop, 0));
        Assert.Null(PlayAfter(19, ClipNames.BoneChewLoop, 1));
        Assert.NotNull(PlayAfter(1, ClipNames.BoneChewLoop, 1));
        Assert.Null(PlayAfter(19, ClipNames.BoneChewLoop, 1));
    }

    [Fact]
    public void StillYipsWhenYouPickHimUpWhileHeWaitsQuietly()
    {
        _now = new SoundMoment { WaitsQuietly = true };

        Assert.NotNull(Play(ClipNames.PickUp, 0));
    }

    [Theory]
    [InlineData(ClipNames.WalkLoop, 0)]
    [InlineData(ClipNames.StopWalk, 4)]
    public void WalksSilentlyUnlessHisStepsAreHeard(string clip, int frame)
    {
        Assert.Null(Play(clip, frame));

        _now = new SoundMoment { StepsAreHeard = true };

        Assert.NotNull(Play(clip, frame));
    }

    [Fact]
    public void WhinesSadlyWhenHeReachesYouAtMostEveryTenMinutes()
    {
        Assert.Null(Play(ClipNames.LookTurn, 3));

        _now = new SoundMoment { HasReachedYou = true };
        Assert.Null(Play(ClipNames.LookTurn, 2));
        Assert.Equal("sad_whine_1.wav", Play(ClipNames.LookTurn, 3)!.File);

        Assert.Null(PlayAfter(599, ClipNames.LookTurn, 3));
        Assert.NotNull(PlayAfter(1, ClipNames.LookTurn, 3));
    }

    [Fact]
    public void DroppingTheRopeDoesNotSoundLikeABall()
    {
        _now = new SoundMoment { PlaysWithTheRope = true };
        Assert.Null(Play(ClipNames.BallDrop, 4));

        _now = new SoundMoment();
        Assert.NotNull(Play(ClipNames.BallDrop, 4));
    }

    [Fact]
    public void RustlesOnlyWhenHeGivesAParcel()
    {
        Assert.Null(Play(ClipNames.BallGive, 1));

        _now = new SoundMoment { GivesPresent = true };

        Assert.Null(Play(ClipNames.BallGive, 0));
        Assert.Equal("paper_1.wav", Play(ClipNames.BallGive, 1)!.File);
    }

    [Fact]
    public void OnlyTheMealsChewingFollowsTheBiteLoudness()
    {
        _now = new SoundMoment { BiteLoudness = 0.5 };

        Assert.Equal(0.25, Play(ClipNames.EatLoop, 2)!.Volume, 6);
        Assert.Equal(0.5, Play(ClipNames.SnackCrunch, 20)!.Volume, 6);
    }

    [Theory]
    [InlineData(60, 60 / 405.0)]
    [InlineData(202.5, 0.5)]
    [InlineData(405, 1)]
    [InlineData(1500, 1)]
    public void TheHarderTheBallLandsTheLouderItBounces(double speed, double loudness)
    {
        SoundToPlay bounce = _chooser.ForBounce(speed)!;

        Assert.Equal("bounce_1.wav", bounce.File);
        Assert.Equal(0.5 * loudness, bounce.Volume, 6);
    }

    [Fact]
    public void ASoftLandingMutedOrInAQuietTimeMakesNoBounce()
    {
        Assert.Null(_chooser.ForBounce(59.9));

        _user.Change(_user.Value with { IsMuted = true });
        Assert.Null(_chooser.ForBounce(405));

        _user.Change(_user.Value with { IsMuted = false });
        _foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        Assert.Null(_chooser.ForBounce(405));
    }
    [Fact]
    public void TheFlightKeepsItsPitchSoItEndsAsThePieceLands()
    {
        for (int i = 0; i < 50; i++)
        {
            Assert.Equal(1, _chooser.ForCollect(SoundNames.CollectFly, isShowHidden: false)!.Pitch);
        }

        Assert.NotEqual(1, _chooser.ForCollect(SoundNames.CollectBone, isShowHidden: false)!.Pitch);
    }

    [Fact]
    public void ALouderCollectSoundPlaysLouder()
    {
        double normal = _chooser.ForCollect(SoundNames.CollectBone, isShowHidden: false)!.Volume;

        Assert.Equal(1.2 * normal, _chooser.ForCollect(SoundNames.CollectBone, isShowHidden: false, loudness: 1.2)!.Volume, 6);
        Assert.Null(_chooser.ForCollect(SoundNames.CollectBone, isShowHidden: true, loudness: 1.2));
    }

    [Theory]
    [InlineData(SoundNames.CollectFly)]
    [InlineData(SoundNames.CollectBone)]
    [InlineData(SoundNames.CollectClothes)]
    public void CollectingIsSilentWhenHiddenMutedOrInAQuietTime(string sound)
    {
        Assert.Equal(0.5, _chooser.ForCollect(sound, isShowHidden: false)!.Volume);
        Assert.Null(_chooser.ForCollect(sound, isShowHidden: true));

        _user.Change(_user.Value with { IsMuted = true });
        Assert.Null(_chooser.ForCollect(sound, isShowHidden: false));

        _user.Change(_user.Value with { IsMuted = false });
        _foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        _time.Advance(new RondaSettings().QuietRecheckAfter);
        Assert.Null(_chooser.ForCollect(sound, isShowHidden: false));
    }

    [Fact]
    public void ABiteOfTheBookIsAlwaysTheAskedVersionAtItsOwnPitch()
    {
        for (int i = 0; i < 20; i++)
        {
            Assert.Equal(new SoundToPlay("book_bite_3.wav", 0.5, 1), _chooser.ForBook(new BookSound(SoundNames.BookBite, Version: 2)));
        }
    }

    [Fact]
    public void TheBookIsSilentWhenMutedOrInAQuietTime()
    {
        BookSound bite = new(SoundNames.BookBite);
        _user.Change(_user.Value with { IsMuted = true });
        Assert.Null(_chooser.ForBook(bite));

        _user.Change(_user.Value with { IsMuted = false });
        _foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        Assert.Null(_chooser.ForBook(bite));
    }
}
