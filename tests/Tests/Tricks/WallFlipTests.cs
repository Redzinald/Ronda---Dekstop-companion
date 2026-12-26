using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Tricks;

using Tests.BoneFetch;
using Tests.Play;

namespace Tests.Tricks;

public class WallFlipTests
{
    private const int FarRight = 1920 - BoneScene.Width;
    private const int FlipRoom = 126 * 2;

    private readonly List<Trick> _finished = [];
    private readonly List<(string Clip, int Frame, Coordinates At, Facing Facing)> _track = [];

    [Theory]
    [InlineData(500)]
    [InlineData(100)]
    [InlineData(60)]
    [InlineData(0)]
    public void FlipsOffTheLeftWallAndLandsOnTheFloor(int dogX)
    {
        BoneScene scene = Flip(dogX);

        Assert.Equal(FlipRoom, FlipFrames()[0].At.X);
        Assert.Equal(-15 * 2, FlipFrames().Min(each => each.At.X));
        Assert.Equal(FetchScene.StandingTop - (53 * 2), FlipFrames().Min(each => each.At.Y));
        Assert.All(FlipFrames(), each => Assert.Equal(Facing.Left, each.Facing));
        Assert.Equal(new Coordinates(50 * 2, FetchScene.StandingTop), scene.Position);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(100)]
    [InlineData(60)]
    [InlineData(0)]
    public void MirrorsEveryStepOnTheRight(int room)
    {
        _ = Flip(room);
        List<(string Clip, int Frame, Coordinates At, Facing Facing)> left = [.. _track];
        _track.Clear();
        _finished.Clear();

        _ = Flip(FarRight - room);

        Assert.Equal(left.Select(each => (each.Clip, each.Frame, FarRight - each.At.X, each.At.Y, each.Facing.Opposite())), _track.Select(each => (each.Clip, each.Frame, each.At.X, each.At.Y, each.Facing)));
    }

    [Fact]
    public void RunsAwayThenTurnsWhenTheWallIsTooClose()
    {
        _ = Flip(100);

        Assert.Equal(
            [ClipNames.StartRun, ClipNames.RunLoop, ClipNames.StopRun, ClipNames.StartRun],
            _track.Where(each => each.Frame == 0).Select(each => each.Clip).Take(4));
        Assert.All(_track.TakeWhile(each => each.Clip != ClipNames.StopRun), each => Assert.Equal(Facing.Right, each.Facing));
        Assert.All(_track.SkipWhile(each => each.Clip != ClipNames.StopRun).SkipWhile(each => each.Clip == ClipNames.StopRun), each => Assert.Equal(Facing.Left, each.Facing));
    }

    [Fact]
    public void StaysOnTheFloorUntilTheFlip()
    {
        _ = Flip(900);

        Assert.All(_track.Where(each => each.Clip != ClipNames.TrickFlip), each => Assert.Equal(FetchScene.StandingTop, each.At.Y));
    }

    [Fact]
    public void FinishesOnceAsTheLastFrameStarts()
    {
        BoneScene scene = Flip(500);

        Assert.Equal(ClipNames.TrickFlip, scene.Player.CurrentClip);
        Assert.Equal(73, scene.Player.CurrentFrame);
        scene.Run(TimeSpan.FromSeconds(10));

        Assert.Equal([Trick.Backflip], _finished);
    }

    [Theory]
    [InlineData(ClipNames.RunLoop, 2)]
    [InlineData(ClipNames.TrickFlip, 10)]
    public void AGrabCancelsItWithoutCounting(string clip, int frame)
    {
        BoneScene scene = Ask(500);
        scene.RunUntil(() => scene.Player.CurrentClip == clip && scene.Player.CurrentFrame == frame);

        scene.PickUpAndDrop();
        Coordinates landed = scene.Position;
        scene.Run(TimeSpan.FromSeconds(5));

        Assert.Empty(_finished);
        Assert.True(scene.Performing.CanAsk);
        Assert.Equal(landed, scene.Position);
        Assert.Equal(FetchScene.StandingTop, scene.Position.Y);
    }

    [Fact]
    public void FlipsAgainAfterAGrab()
    {
        BoneScene scene = Ask(500);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.TrickFlip && scene.Player.CurrentFrame == 10);
        scene.PickUpAndDrop();

        scene.Performing.Request(Trick.Backflip);
        scene.RunUntil(() => _finished.Count == 1);

        Assert.Equal(FetchScene.StandingTop, scene.Position.Y);
        Assert.Contains(scene.Position.X, new[] { 100, FarRight - 100 });
    }

    [Fact]
    public void CallsItOffWithoutCountingWhenThereIsNoFreeWall()
    {
        BoneScene scene = Ask(500, BoneScene.LeftMonitor, BoneScene.RightMonitor);

        scene.Run(TimeSpan.FromSeconds(5));

        Assert.False(scene.WallFlip.HasFreeWall);
        Assert.Empty(_finished);
        Assert.DoesNotContain(ClipNames.StartRun, scene.Started);
        Assert.Equal(500, scene.Position.X);
        Assert.True(scene.Performing.CanAsk);
    }

    private BoneScene Flip(int dogX)
    {
        BoneScene scene = Ask(dogX);
        while (_finished.Count == 0)
        {
            scene.Run(scene.Settings.TickInterval);
            if (scene.Player.CurrentClip is ClipNames.StartRun or ClipNames.RunLoop or ClipNames.StopRun or ClipNames.TrickFlip)
            {
                _track.Add((scene.Player.CurrentClip, scene.Player.CurrentFrame, scene.Position, scene.Turning.Facing));
            }
        }

        return scene;
    }

    private BoneScene Ask(int dogX, params SpaceWithoutTaskbar[] others)
    {
        BoneScene scene = new(dogX, others: others);
        scene.Performing.Finished += _finished.Add;
        scene.Bones.Add(scene.Teaching.PriceOf(Trick.Backflip));
        Assert.True(scene.Teaching.TryTeach(Trick.Backflip));
        return scene;
    }

    private List<(string Clip, int Frame, Coordinates At, Facing Facing)> FlipFrames()
    {
        return [.. _track.Where(each => each.Clip == ClipNames.TrickFlip)];
    }
}
