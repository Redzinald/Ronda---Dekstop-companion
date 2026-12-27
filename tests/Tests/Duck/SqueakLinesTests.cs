using Core.Animation;
using Core.Duck;
using Core.Pet;
using Core.Sound;

using Tests.BoneFetch;
using Tests.Play;

namespace Tests.Duck;

public class SqueakLinesTests
{
    private readonly BoneScene _scene = new(500);
    private readonly SqueakLines _lines;
    private int _started;

    public SqueakLinesTests()
    {
        Dictionary<string, IReadOnlyList<SoundCue>> cues = new()
        {
            [ClipNames.DuckPull] = [new SoundCue(60, SoundNames.DuckSqueakLong), new SoundCue(168, "step"), new SoundCue(170, SoundNames.DuckSqueak)],
            [ClipNames.DuckDig] = [new SoundCue(8, SoundNames.DuckSqueakSmall)],
        };
        _lines = new SqueakLines(_scene.Player, FetchScene.Clips, new SoundCatalog(new Dictionary<string, IReadOnlyList<string>>(), cues), _scene.Duck, _scene.Turning, _scene.Time);
        _lines.Started += () => _started++;
        _scene.DuckTrip.Request();
        _scene.RunUntil(() => _scene.Duck.IsShown);
    }

    [Fact]
    public void PopOutAboveTheLooseDuckAtEveryBounceAndFollowIt()
    {
        int squeaks = 0;
        _scene.Duck.Squeaked += _ => squeaks++;
        _scene.RunUntil(() => _lines.Look is not null);
        Assert.InRange(_lines.Look!.Row, 0, 2);

        while (!_scene.Duck.IsAtRest)
        {
            _scene.Run(_scene.Settings.TickInterval);
            Assert.True(_lines.Look is null || _lines.Look.Center == _scene.Duck.Center);
        }

        Assert.Equal(squeaks, _started);
        _scene.Run(TimeSpan.FromSeconds(0.4));
        Assert.Null(_lines.Look);
    }

    [Theory]
    [InlineData(ClipNames.DuckPull, 60, 8)]
    [InlineData(ClipNames.DuckPull, 170, 4)]
    [InlineData(ClipNames.DuckDig, 8, 6)]
    public void ComeOutInFrontOfHimWhenHeBitesIt(string clip, int frame, int row)
    {
        _scene.RunUntil(() => _scene.Player.CurrentClip == clip && _scene.Player.CurrentFrame == frame);

        SqueakLook look = Assert.IsType<SqueakLook>(_lines.Look);
        Coordinates duck = Assert.IsType<Coordinates>(_scene.DuckSpot.DuckAt(_scene.Position, FetchScene.Window));
        Assert.Equal((0, row, _scene.Turning.Facing), (look.Column, look.Row, look.Facing));
        Assert.InRange(Math.Abs(look.Center.X - duck.X), 0, 2);
        Assert.InRange(Math.Abs(look.Center.Y - duck.Y), 0, 4);
    }

    [Fact]
    public void ShowWhenYouSqueezeItButNotWhenItFillsUpAgain()
    {
        _scene.RunUntil(() => _scene.Duck.IsAtRest);
        _started = 0;

        _scene.Duck.Press(_scene.Duck.Center);
        _scene.Cursor.X = _scene.Duck.Center.X;
        _scene.Cursor.Y = _scene.Duck.Center.Y;
        _scene.Duck.Release();

        Assert.Equal(1, _started);
    }
}
