using Core.Animation;
using Core.Pet;

namespace Tests.Play;

public class ThrowWaitTests
{
    private static readonly Coordinates OnHisRight = new(1200, 600);
    private static readonly Coordinates OnHisLeft = new(200, 600);

    private static FetchScene HoldingTheBall(Coordinates at, bool walksAround = false, int dogX = 500)
    {
        FetchScene scene = new(ClipNames.CatchLow, dogX, walksAround);
        GrabTheBall(scene, at);
        return scene;
    }

    private static void GrabTheBall(FetchScene scene, Coordinates at)
    {
        scene.Ball.Throw(at, Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);
        scene.Ball.Grab(scene.Ball.Center);
    }

    private static void WaitUntilPlaying(FetchScene scene, string clip)
    {
        scene.FramesUntil(() => scene.Player.CurrentClip == clip);
    }

    private static IEnumerable<string> WaitClips(FetchScene scene)
    {
        return scene.Started.Where(clip => clip.StartsWith("wait_", StringComparison.Ordinal));
    }

    [Fact]
    public void StepsExcitedlyTwiceThenBowsForAsLongAsYouHoldTheBall()
    {
        FetchScene scene = HoldingTheBall(OnHisRight);

        scene.FramesUntil(() => scene.Started.Count(clip => clip == ClipNames.WaitBowLoop) == 3);

        Assert.Equal(PetState.WaitingForThrow, scene.Pet.State);
        Assert.Equal(
            [ClipNames.WaitFeetStart, ClipNames.WaitFeetLoop, ClipNames.WaitFeetLoop, ClipNames.WaitBowStart, ClipNames.WaitBowLoop, ClipNames.WaitBowLoop, ClipNames.WaitBowLoop],
            WaitClips(scene));
        Assert.Equal(500, scene.Position.X);
    }

    [Fact]
    public void TurnsToFaceTheBall()
    {
        FetchScene right = HoldingTheBall(OnHisRight);
        FetchScene left = HoldingTheBall(OnHisLeft);
        left.Turning.Face(Facing.Right);

        WaitUntilPlaying(right, ClipNames.WaitFeetStart);
        WaitUntilPlaying(left, ClipNames.WaitFeetStart);

        Assert.Equal(Facing.Right, right.Turning.Facing);
        Assert.Equal(Facing.Left, left.Turning.Facing);
    }

    [Theory]
    [InlineData(ClipNames.WaitFeetLoop)]
    [InlineData(ClipNames.WaitBowLoop)]
    public void TurnsWithTheBallWhenYouCarryItPastHim(string during)
    {
        FetchScene scene = HoldingTheBall(OnHisRight);
        WaitUntilPlaying(scene, during);

        _ = scene.Ball.Hold(OnHisLeft, FetchScene.WorkArea);
        scene.Frames(1);

        Assert.Equal(Facing.Left, scene.Turning.Facing);
        Assert.Equal((during, 1), (scene.Player.CurrentClip, scene.Player.CurrentFrame));
    }

    [Fact]
    public void DoesNotFlickerWhileTheBallIsRightAboveHim()
    {
        FetchScene scene = HoldingTheBall(OnHisRight);
        WaitUntilPlaying(scene, ClipNames.WaitFeetLoop);
        int middle = FetchScene.Window.CenterOf(scene.Position).X;

        foreach (int offset in new[] { -10, 10, -10 })
        {
            _ = scene.Ball.Hold(new Coordinates(middle + offset, 600), FetchScene.WorkArea);
            scene.Frames(1);
            Assert.Equal(Facing.Right, scene.Turning.Facing);
        }
    }

    [Fact]
    public void WaitsRightAfterGivingYouTheBallFromHisMouth()
    {
        FetchScene scene = new(ClipNames.CatchMid);
        scene.Play.Request();
        WaitUntilPlaying(scene, ClipNames.BallHoldLoop);

        scene.Ball.Grab(scene.Ball.Center);
        WaitUntilPlaying(scene, ClipNames.WaitFeetStart);

        int start = scene.Track.FindIndex(each => each.Clip == ClipNames.WaitFeetStart);
        Assert.Equal(ClipNames.BallGive, scene.Track[start - 1].Clip);
    }

    [Fact]
    public void DoesNotWaitWhenNobodyHoldsTheBall()
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Play.Request();

        scene.Frames(200);

        Assert.Empty(WaitClips(scene));
    }

    [Theory]
    [InlineData(PetEvent.WanderDue)]
    [InlineData(PetEvent.FoodServed)]
    [InlineData(PetEvent.ChaseStarted)]
    [InlineData(PetEvent.PettingStarted)]
    [InlineData(PetEvent.DragStarted)]
    [InlineData(PetEvent.Dropped)]
    public void DoesNotWaitWhileHeIsBusy(PetEvent busy)
    {
        FetchScene scene = HoldingTheBall(OnHisRight);
        scene.Pet.Handle(busy);

        for (int step = 0; step < 10; step++)
        {
            scene.Time.Advance(scene.Settings.ClickMaxDuration);
            scene.ThrowWait.Step(scene.Position, FetchScene.WorkArea, scene.WorkAreas, FetchScene.Window);
        }

        Assert.Empty(WaitClips(scene));
    }

    [Fact]
    public void WaitsOnlyOnceHisMenuIsClosed()
    {
        FetchScene scene = HoldingTheBall(OnHisRight);
        scene.Menu.Open();
        scene.Frames(20);
        Assert.Empty(WaitClips(scene));

        scene.Menu.Close();
        scene.Frames(1);

        Assert.Equal(PetState.WaitingForThrow, scene.Pet.State);
    }

    [Fact]
    public void AQuickGrabIsJustAThrow()
    {
        FetchScene scene = HoldingTheBall(OnHisRight);
        scene.Frames(1);

        scene.Ball.Release();
        scene.FramesUntil(() => scene.Ball.IsWithRonda);

        Assert.Empty(WaitClips(scene));
    }

    [Theory]
    [InlineData(ClipNames.WaitFeetStart, ClipNames.WaitFeetEnd, 4)]
    [InlineData(ClipNames.WaitFeetLoop, ClipNames.WaitFeetEnd, 4)]
    [InlineData(ClipNames.WaitBowStart, ClipNames.WaitBowEnd, 10)]
    [InlineData(ClipNames.WaitBowLoop, ClipNames.WaitBowEnd, 10)]
    public void GetsUpAtOnceWhenYouThrowThenFetches(string during, string end, int endFrames)
    {
        FetchScene scene = HoldingTheBall(OnHisRight);
        WaitUntilPlaying(scene, during);
        int thrownAt = scene.Track.Count;

        scene.Ball.Release();
        scene.Frames(endFrames + 1);

        Assert.All(scene.Track[thrownAt..^1], each => Assert.Equal(end, each.Clip));
        Assert.Equal((ClipNames.StartRun, 0), (scene.Track[^1].Clip, scene.Track[^1].Frame));
        Assert.Equal(PetState.Fetching, scene.Pet.State);

        scene.FramesUntil(() => scene.Ball.IsWithRonda);
        Assert.InRange(scene.BallOnTheCatchFrame!.X - scene.MouthOnTheCatchFrame!.X, -3, 3);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GivesUpAfterTenSecondsAndWalksAwayFromTheCursor(bool ballOnHisRight)
    {
        FetchScene scene = HoldingTheBall(ballOnHisRight ? new(1500, 600) : new(300, 600), walksAround: true, dogX: 900);
        WaitUntilPlaying(scene, ClipNames.WaitFeetStart);
        long started = scene.Time.GetTimestamp();

        WaitUntilPlaying(scene, ClipNames.WaitBowEnd);
        TimeSpan waited = scene.Time.GetElapsedTime(started);
        (string Clip, int Frame, int X) last = scene.Track[^2];
        scene.FramesUntil(() => scene.Pet.State == PetState.Idle);

        Assert.InRange(waited, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10 + (25 / 16.0)));
        Assert.Equal((ClipNames.WaitBowLoop, 23), (last.Clip, last.Frame));
        List<string> after = [.. scene.Started.SkipWhile(clip => clip != ClipNames.WaitBowEnd)];
        Assert.Equal([ClipNames.WaitBowEnd, ClipNames.StartWalk, ClipNames.WalkLoop], after[..3]);
        Assert.Equal(ClipNames.StopWalk, after[^1]);
        Assert.Equal(ballOnHisRight ? Facing.Left : Facing.Right, scene.Turning.Facing);
        Assert.Equal(ballOnHisRight, scene.Position.X < 900);
    }

    [Fact]
    public void OnlyTurnsAwayWhenHeIsNotAllowedToWalkAround()
    {
        FetchScene scene = HoldingTheBall(OnHisRight);
        WaitUntilPlaying(scene, ClipNames.WaitBowEnd);

        scene.Frames(100);

        Assert.Equal(PetState.Idle, scene.Pet.State);
        Assert.Equal(Facing.Left, scene.Turning.Facing);
        Assert.Equal(500, scene.Position.X);
    }

    [Fact]
    public void WaitsOncePerHold()
    {
        FetchScene scene = HoldingTheBall(OnHisRight);
        WaitUntilPlaying(scene, ClipNames.WaitBowEnd);
        scene.Started.Clear();

        scene.Frames(400);
        Assert.Empty(WaitClips(scene));

        scene.Ball.Release();
        scene.Ball.Grab(scene.Ball.Center);
        WaitUntilPlaying(scene, ClipNames.WaitFeetStart);
    }

    [Theory]
    [InlineData(ClipNames.WaitBowEnd)]
    [InlineData(ClipNames.StartWalk)]
    [InlineData(ClipNames.WalkLoop)]
    public void StillFetchesAThrowAfterGivingUp(string during)
    {
        FetchScene scene = HoldingTheBall(OnHisRight, walksAround: true);
        WaitUntilPlaying(scene, during);

        scene.Ball.Release();

        scene.FramesUntil(() => scene.Ball.IsWithRonda);
    }

    [Fact]
    public void PickingHimUpEndsTheWaiting()
    {
        FetchScene scene = HoldingTheBall(OnHisRight);
        WaitUntilPlaying(scene, ClipNames.WaitBowLoop);
        Coordinates cursor = scene.Position + new Coordinates(96, 96);

        scene.GrabAndDrop.Press(cursor, scene.Position, FetchScene.Window);
        _ = scene.GrabAndDrop.Hold(cursor + new Coordinates(40, -40), scene.Position, FetchScene.WorkArea, FetchScene.Window);
        scene.Started.Clear();
        scene.Frames(200);

        Assert.Equal(PetState.Dragged, scene.Pet.State);
        Assert.Empty(WaitClips(scene));
    }
}
