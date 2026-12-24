using Core.Animation;
using Core.Hiding;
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
            ["hm"] = ["hm_1.wav"],
            [SoundNames.Whine] = ["whine_1.wav"],
            [SoundNames.Bark] = ["bark_1.wav", "bark_2.wav", "bark_3.wav"],
        },
        new Dictionary<string, IReadOnlyList<SoundCue>>
        {
            [ClipNames.PickUp] = [new SoundCue(0, "yip")],
            [ClipNames.Land] = [new SoundCue(0, "land")],
            [ClipNames.BoneToss] = [new SoundCue(0, "hm")],
            [ClipNames.OfferLoop] = [new SoundCue(0, "hm")],
            [ClipNames.BowlAskPaw] = [new SoundCue(0, "hm")],
            ["head_tilt"] = [new SoundCue(1, "hm", Chance: 0)],
        });

    private readonly FakeTimeProvider _time = new();
    private readonly CurrentUserSettings _user = new(new FakeSettingsStore());
    private readonly FakeForegroundApp _foreground = new();
    private readonly FakeIdleMonitor _idle;
    private readonly SoundChooser _chooser;

    public SoundChooserTests()
    {
        RondaSettings settings = new();
        _idle = new FakeIdleMonitor(_time);
        _chooser = new SoundChooser(Sounds, settings, _user, new QuietTimes(_user, new FullscreenFinder(_foreground, settings, _time), new FakeMicrophone(), settings, _time), _idle, _time, new Random(1));
    }

    [Fact]
    public void PlaysTheCueOnlyOnItsFrame()
    {
        Assert.StartsWith("yip_", _chooser.ForFrame(ClipNames.PickUp, 0)!.File);
        Assert.Null(_chooser.ForFrame(ClipNames.PickUp, 1));
        Assert.Null(_chooser.ForFrame(ClipNames.IdleLoop, 0));
    }

    [Fact]
    public void PlaysAtHalfVolumeByDefaultWithASmallPitchChange()
    {
        for (int i = 0; i < 100; i++)
        {
            SoundToPlay sound = _chooser.ForFrame(ClipNames.Land, 0)!;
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
        Assert.NotNull(_chooser.ForFrame(clip, 0));

        _time.Advance(TimeSpan.FromMinutes(3));
        Assert.Null(_chooser.ForFrame(clip, 0));
        Assert.NotNull(_chooser.ForFrame(ClipNames.Land, 0));

        _idle.Input();
        Assert.NotNull(_chooser.ForFrame(clip, 0));
    }

    [Fact]
    public void NeverPicksTheSameVersionTwiceInARow()
    {
        string previous = _chooser.ForFrame(ClipNames.PickUp, 0)!.File;
        for (int i = 0; i < 50; i++)
        {
            _time.Advance(TimeSpan.FromSeconds(3));
            string next = _chooser.ForFrame(ClipNames.PickUp, 0)!.File;

            Assert.NotEqual(previous, next);
            previous = next;
        }
    }

    [Fact]
    public void WaitsForTheCooldownBeforePlayingItAgain()
    {
        Assert.NotNull(_chooser.ForFrame(ClipNames.PickUp, 0));

        _time.Advance(TimeSpan.FromSeconds(2));
        Assert.Null(_chooser.ForFrame(ClipNames.PickUp, 0));

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.NotNull(_chooser.ForFrame(ClipNames.PickUp, 0));
    }

    [Fact]
    public void SkipsACueWhenItsChanceSaysNo()
    {
        Assert.Null(_chooser.ForFrame("head_tilt", 1));
    }

    [Fact]
    public void WhinesOnceWhenHeldLongEnough()
    {
        _chooser.ForFrame(ClipNames.PickUp, 0);

        _time.Advance(TimeSpan.FromSeconds(5.9));
        Assert.Null(_chooser.ForFrame(ClipNames.DraggedLoop, 0));

        _time.Advance(TimeSpan.FromSeconds(0.2));
        Assert.Equal("whine_1.wav", _chooser.ForFrame(ClipNames.DraggedLoop, 1)!.File);

        _time.Advance(TimeSpan.FromSeconds(20));
        Assert.Null(_chooser.ForFrame(ClipNames.DraggedLoop, 2));
    }

    [Fact]
    public void WhinesAgainOnTheNextHold()
    {
        _chooser.ForFrame(ClipNames.PickUp, 0);
        _time.Advance(TimeSpan.FromSeconds(20));
        Assert.NotNull(_chooser.ForFrame(ClipNames.DraggedLoop, 0));

        _chooser.ForFrame(ClipNames.Regrab, 0);
        _time.Advance(TimeSpan.FromSeconds(11));
        Assert.Equal("whine_1.wav", _chooser.ForFrame(ClipNames.DraggedBlink, 0)!.File);
    }

    [Fact]
    public void WhinesOnceTheCooldownEndsWhenGrabbedAgainSoon()
    {
        _chooser.ForFrame(ClipNames.PickUp, 0);
        _time.Advance(TimeSpan.FromSeconds(6));
        Assert.NotNull(_chooser.ForFrame(ClipNames.DraggedLoop, 0));

        _time.Advance(TimeSpan.FromSeconds(1));
        _chooser.ForFrame(ClipNames.PickUp, 0);
        _time.Advance(TimeSpan.FromSeconds(6));
        Assert.Null(_chooser.ForFrame(ClipNames.DraggedLoop, 0));

        _time.Advance(TimeSpan.FromSeconds(3));
        Assert.Equal("whine_1.wav", _chooser.ForFrame(ClipNames.DraggedLoop, 1)!.File);
    }

    [Fact]
    public void PlaysNothingWhenMuted()
    {
        _user.Change(_user.Value with { IsMuted = true });

        Assert.Null(_chooser.ForFrame(ClipNames.PickUp, 0));
        Assert.Null(_chooser.TestBark());
        Assert.False(_chooser.CanPlay);
    }

    [Fact]
    public void KeepsQuietWhileAFullscreenAppIsInFrontButStillPlaysTheTestBark()
    {
        _foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);

        Assert.Null(_chooser.ForFrame(ClipNames.PickUp, 0));
        Assert.NotNull(_chooser.TestBark());
    }

    [Fact]
    public void PlaysASoundWithItsOwnLoudnessQuieter()
    {
        RondaSettings settings = new() { SoundLoudness = new Dictionary<string, double> { ["land"] = 0.6 } };
        SoundChooser chooser = new(Sounds, settings, _user, new QuietTimes(_user, new FullscreenFinder(_foreground, settings, _time), new FakeMicrophone(), settings, _time), _idle, _time, new Random(1));

        Assert.Equal(0.3, chooser.ForFrame(ClipNames.Land, 0)!.Volume, 6);
        Assert.Equal(0.5, chooser.ForFrame(ClipNames.PickUp, 0)!.Volume, 6);
    }

    [Theory]
    [InlineData(80, 0.8)]
    [InlineData(100, 1.0)]
    [InlineData(5, 0.05)]
    [InlineData(150, 1.0)]
    public void PlaysAtTheUsersVolume(int volume, double expected)
    {
        _user.Change(_user.Value with { Volume = volume });

        Assert.Equal(expected, _chooser.ForFrame(ClipNames.Land, 0)!.Volume, 6);
        Assert.Equal(expected, _chooser.TestBark()!.Volume, 6);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-10)]
    public void PlaysNothingAtZeroVolume(int volume)
    {
        _user.Change(_user.Value with { Volume = volume });

        Assert.Null(_chooser.ForFrame(ClipNames.PickUp, 0));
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
}
