using Core.Animation;
using Core.Settings;
using Core.Sound;

using Microsoft.Extensions.Time.Testing;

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
        },
        new Dictionary<string, IReadOnlyList<SoundCue>>
        {
            [ClipNames.PickUp] = [new SoundCue(0, "yip")],
            [ClipNames.Land] = [new SoundCue(0, "land")],
            ["head_tilt"] = [new SoundCue(1, "hm", Chance: 0)],
        });

    private readonly FakeTimeProvider _time = new();
    private readonly CurrentUserSettings _user = new(new FakeSettingsStore());
    private readonly SoundChooser _chooser;

    public SoundChooserTests()
    {
        _chooser = new SoundChooser(Sounds, new RondaSettings(), _user, _time, new Random(1));
    }

    [Fact]
    public void PlaysTheCueOnlyOnItsFrame()
    {
        Assert.StartsWith("yip_", _chooser.ForFrame(ClipNames.PickUp, 0)!.File);
        Assert.Null(_chooser.ForFrame(ClipNames.PickUp, 1));
        Assert.Null(_chooser.ForFrame(ClipNames.IdleLoop, 0));
    }

    [Fact]
    public void PlaysAtTheSettingsVolumeWithASmallPitchChange()
    {
        for (int i = 0; i < 100; i++)
        {
            SoundToPlay sound = _chooser.ForFrame(ClipNames.Land, 0)!;
            _time.Advance(TimeSpan.FromSeconds(1));

            Assert.Equal(0.5, sound.Volume);
            Assert.InRange(sound.Pitch, 0.95, 1.05);
        }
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
    }
}
