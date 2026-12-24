using Core.BoneCollect;
using Core.Ground;
using Core.Pet;
using Core.Settings;
using Core.Shop;

using Microsoft.Extensions.Time.Testing;

using Tests.Ground;
using Tests.Menu.Scene;
using Tests.Pet;

namespace Tests.BoneCollect;

public class BoneShowTests
{
    private const double Scale = 2;

    private static readonly SpaceWithoutTaskbar Main = FullHdMonitor.WorkArea;
    private static readonly Coordinates Mouth = new(300, 950);
    private static readonly Coordinates Middle = new(960, 516 - 12);
    private static readonly Coordinates BoneInFrame = new(168, 128);

    private readonly FakeTimeProvider _time = new();
    private readonly FakeSystemAnimations _animations = new();
    private readonly BoneShow _show;

    public BoneShowTests()
    {
        _show = new BoneShow(_animations, _time, new RondaSettings());
    }

    private BoneShowLook After(double seconds)
    {
        _time.Advance(TimeSpan.FromSeconds(seconds));
        BoneShowLook? look = _show.Now;
        Assert.NotNull(look);
        return look;
    }

    [Fact]
    public void ShowsNothingUntilABoneIsTaken()
    {
        Assert.Null(_show.Now);
    }

    [Fact]
    public void StartsExactlyWhereTheBoneWas()
    {
        _show.Start(Mouth, Main, Scale);

        Assert.Equal(new BoneShowLook("bone_fly", 0, Mouth, Mouth - BoneInFrame), _show.Now);
    }

    [Fact]
    public void FliesFor2SecondsAndEndsExactlyInTheMiddle()
    {
        _show.Start(Mouth, Main, Scale);

        BoneShowLook last = After(1.999);
        Assert.Equal(("bone_fly", 47), (last.Strip, last.Frame));
        Assert.Equal(Middle, last.BoneCenter);

        Assert.Equal(new BoneShowLook("bone_shine", 0, Middle, Middle - BoneInFrame), After(0.001));
    }

    [Fact]
    public void RisesFirstAndThenDriftsSideways()
    {
        _show.Start(Mouth, Main, Scale);

        Coordinates bone = After(0.7).BoneCenter;

        double sideways = (bone.X - Mouth.X) / (double)(Middle.X - Mouth.X);
        double up = (bone.Y - Mouth.Y) / (double)(Middle.Y - Mouth.Y);
        Assert.True(up > sideways + 0.1, $"up {up}, sideways {sideways}");
    }

    [Fact]
    public void ShinesThroughEveryFrameAndIsThenOver()
    {
        _show.Start(Mouth, Main, Scale);
        _time.Advance(TimeSpan.FromSeconds(2));

        List<int> frames = [];
        while (_show.Now is { } look)
        {
            Assert.Equal("bone_shine", look.Strip);
            frames.Add(look.Frame);
            _time.Advance(TimeSpan.FromSeconds(1 / 16.0));
        }

        Assert.Equal(Enumerable.Range(0, 40), frames);
    }

    [Fact]
    public void ASecondBoneStartsItAgainFromThere()
    {
        int started = 0;
        _show.Started += () => started++;
        _show.Start(Mouth, Main, Scale);
        After(3);

        Coordinates second = new(1500, 900);
        _show.Start(second, Main, Scale);

        Assert.Equal(new BoneShowLook("bone_fly", 0, second, second - BoneInFrame), _show.Now);
        Assert.Equal(2, started);
    }

    [Fact]
    public void LandsInTheMiddleOfAMonitorLeftOfAndAboveTheMainOne()
    {
        _show.Start(new Coordinates(-1800, -100), new SpaceWithoutTaskbar(-1920, -1080, 1920, 1040), Scale);

        Assert.Equal(new Coordinates(-960, -560 - 12), After(2).BoneCenter);
    }

    [Fact]
    public void ScalesWithTheScreen()
    {
        _show.Start(Mouth, Main, scale: 3);

        Assert.Equal(Mouth - new Coordinates(252, 192), _show.Now!.Position);
        Assert.Equal(new Coordinates(960, 516 - 18), After(2).BoneCenter);
    }

    [Fact]
    public void StandsStillInTheMiddleFor3SecondsWithWindowsAnimationsOff()
    {
        _animations.AreOn = false;
        _show.Start(Mouth, Main, Scale);

        BoneShowLook still = new("bone_shine", 22, Middle, Middle - BoneInFrame);
        Assert.Equal(still, _show.Now);
        Assert.Equal(still, After(2.999));

        _time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Null(_show.Now);
    }

    [Fact]
    public void AddsOneBoneAtOnce()
    {
        FakePetMemoryStore store = new();
        BoneCollecting collecting = new(new Bones(store), _show, new RondaSettings());

        collecting.Collect(Mouth, Main, Scale);
        Assert.Equal(1, store.Saved.Bones);

        collecting.Collect(Mouth, Main, Scale);
        Assert.Equal(2, store.Saved.Bones);
        Assert.Equal(0, _show.Now!.Frame);
    }
}
