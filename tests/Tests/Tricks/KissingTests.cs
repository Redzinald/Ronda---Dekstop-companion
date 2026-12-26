using Core.Animation;
using Core.Pet;
using Core.Tricks;

using Tests.BoneFetch;
using Tests.Hiding;
using Tests.Play;

namespace Tests.Tricks;

public class KissingTests
{
    private const int Middle = 960;

    private readonly List<Trick> _finished = [];

    [Theory]
    [InlineData(0, Facing.Right)]
    [InlineData(500, Facing.Right)]
    [InlineData(1728, Facing.Left)]
    public void RunsToAboutTheMiddleThenKissesAndEndsIdle(int from, Facing facing)
    {
        BoneScene scene = Asked(from);

        scene.RunUntil(ClipNames.KissTurn);
        Assert.InRange(FetchScene.Window.CenterOf(scene.Position).X, Middle - 60, Middle + 60);
        Assert.Equal(facing, scene.Turning.Facing);
        int standsAt = scene.Position.X;
        scene.RunUntil(() => _finished.Count == 1);

        Assert.Equal([ClipNames.StopRun, ClipNames.KissTurn, ClipNames.KissShow, ClipNames.KissWag], scene.Started.TakeLast(4));
        List<string> run = [.. scene.Started.SkipWhile(clip => clip != ClipNames.StartRun).Skip(1).TakeWhile(clip => clip != ClipNames.StopRun)];
        Assert.NotEmpty(run);
        Assert.All(run, clip => Assert.Equal(ClipNames.RunLoop, clip));
        Assert.Equal(standsAt, scene.Position.X);
    }

    [Theory]
    [InlineData(Middle - 96)]
    [InlineData(Middle - 96 + 150)]
    public void StaysWhereHeIsWhenHeIsNearTheMiddle(int from)
    {
        BoneScene scene = Asked(from);

        scene.RunUntil(() => _finished.Count == 1);

        Assert.DoesNotContain(ClipNames.StartRun, scene.Started);
        Assert.Equal(from, scene.Position.X);
        Assert.Equal([ClipNames.KissTurn, ClipNames.KissShow, ClipNames.KissWag], scene.Started.TakeLast(3));
    }

    [Fact]
    public void CountsOnceAndThenHasHisTreat()
    {
        BoneScene scene = Asked();

        scene.GiveHimTheOfferedSnack();
        scene.RunUntil(ClipNames.SnackSit);

        Assert.Equal([Trick.Kiss], _finished);
        Assert.Single(scene.Started, clip => clip == ClipNames.KissShow);
    }

    [Theory]
    [InlineData(ClipNames.RunLoop)]
    [InlineData(ClipNames.KissTurn)]
    [InlineData(ClipNames.KissShow)]
    [InlineData(ClipNames.KissWag)]
    public void EscEndsItAtOnceWithoutCounting(string during)
    {
        BoneScene scene = Asked();
        scene.RunUntil(during);

        scene.Escape.Press();
        scene.Run(scene.Settings.TickInterval);

        Assert.Equal(ClipNames.IdleLoop, scene.Player.CurrentClip);
        Assert.Equal(PetState.Idle, scene.Pet.State);
        scene.Run(TimeSpan.FromSeconds(20));
        Assert.Empty(_finished);
        Assert.DoesNotContain(ClipNames.HappyBarkOnce, scene.Started);
        Assert.DoesNotContain(ClipNames.SnackSit, scene.Started);
        Assert.True(scene.Performing.CanAsk);
    }

    [Fact]
    public void AnEscFromBeforeHeWasAskedDoesNotEndIt()
    {
        BoneScene scene = new();
        scene.Escape.Press();
        Ask(scene);

        scene.RunUntil(() => _finished.Count == 1);
    }

    [Theory]
    [InlineData(ClipNames.RunLoop)]
    [InlineData(ClipNames.KissTurn)]
    [InlineData(ClipNames.KissWag)]
    public void AGrabEndsItWithoutCounting(string during)
    {
        BoneScene scene = Asked();
        scene.RunUntil(during);

        scene.PickUpAndDrop();
        scene.Run(TimeSpan.FromSeconds(20));

        Assert.Empty(_finished);
        Assert.Equal(PetState.Idle, scene.Pet.State);
        Assert.Null(KissFile.Show.FrameOf(scene.Player.CurrentClip, scene.Player.CurrentFrame));
    }

    [Fact]
    public void DoesNotKissOverAFullscreenApp()
    {
        BoneScene scene = Asked();
        scene.Foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);
        scene.Hiding.Check(FetchScene.Window.CenterOf(scene.Position));

        scene.Run(TimeSpan.FromSeconds(20));

        Assert.True(scene.Hiding.IsHidden);
        Assert.Empty(_finished);
        Assert.DoesNotContain(ClipNames.KissTurn, scene.Started);
    }

    private BoneScene Asked(int from = 500)
    {
        BoneScene scene = new(from);
        Ask(scene);
        return scene;
    }

    private void Ask(BoneScene scene)
    {
        scene.Performing.Finished += trick =>
        {
            Assert.Equal(PetState.Idle, scene.Pet.State);
            _finished.Add(trick);
        };
        scene.Bones.Add(scene.Teaching.PriceOf(Trick.Kiss));
        Assert.True(scene.Teaching.TryTeach(Trick.Kiss));
    }
}
