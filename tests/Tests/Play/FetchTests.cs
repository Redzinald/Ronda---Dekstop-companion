using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Play;

namespace Tests.Play;

public class FetchTests
{
    private const int Floor = FetchScene.Floor;

    private static readonly SpaceWithoutTaskbar LowerMonitorOnTheRight = new(1920, 0, 1920, 1080);
    private static readonly SpaceWithoutTaskbar[] TwoMonitors = [FetchScene.WorkArea, LowerMonitorOnTheRight];

    private static void ThrowAndWaitForTheCatch(FetchScene scene)
    {
        scene.Play.Request();
        scene.FramesUntil(() => scene.Ball.IsWithRonda || scene.Pet.State == PetState.Idle && scene.Ball.IsOut && !scene.Ball.IsMoving);
    }

    private static void LeaveTheBallAt(FetchScene scene, Coordinates center, SpaceWithoutTaskbar area, int pushX = 0)
    {
        scene.Ball.Throw(new Coordinates(1000, 600), Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);
        scene.Ball.Grab(scene.Ball.Center);
        _ = scene.Ball.Hold(center, area);
        scene.Time.Advance(TimeSpan.FromSeconds(1));
        _ = scene.Ball.Hold(center, area);
        scene.Time.Advance(TimeSpan.FromMilliseconds(50));
        _ = scene.Ball.Hold(center with { X = center.X + pushX }, area);
        scene.Ball.Release();
    }

    private static void Fling(FetchScene scene, Coordinates to)
    {
        scene.Ball.Grab(scene.Ball.Center);
        scene.Time.Advance(TimeSpan.FromMilliseconds(200));
        _ = scene.Ball.Hold(to, FetchScene.WorkArea);
        scene.Ball.Release();
    }

    [Theory]
    [InlineData(ClipNames.CatchHigh)]
    [InlineData(ClipNames.CatchMid)]
    public void CatchesAHighOrHeadHeightThrowRightInHisMouth(string throwFor)
    {
        FetchScene scene = new(throwFor);

        ThrowAndWaitForTheCatch(scene);

        Assert.True(scene.Ball.IsWithRonda);
        Assert.Equal(throwFor, scene.Player.CurrentClip);
        Assert.Equal(FetchScene.Clips.CatchFrameOf(throwFor), scene.Player.CurrentFrame);
        Assert.Equal([ClipNames.StartRun, ClipNames.RunLoop, throwFor], scene.StartedSinceTheRun);
        Coordinates ball = scene.BallOnTheCatchFrame!;
        Coordinates mouth = scene.MouthOnTheCatchFrame!;
        Assert.InRange(ball.X - mouth.X, -3, 3);
        Assert.InRange(ball.Y - mouth.Y, -3, 3);
    }

    [Fact]
    public void ScoopsAnOrdinaryThrowUpFromTheGround()
    {
        FetchScene scene = new(ClipNames.CatchLow);

        ThrowAndWaitForTheCatch(scene);

        Assert.True(scene.Ball.IsWithRonda);
        Assert.Equal(ClipNames.CatchLow, scene.Player.CurrentClip);
        Assert.Equal(ClipNames.CatchLow, scene.StartedSinceTheRun.Last());
        Assert.Contains(ClipNames.RunLoop, scene.StartedSinceTheRun);
        Coordinates ball = scene.BallOnTheCatchFrame!;
        Coordinates mouth = scene.MouthOnTheCatchFrame!;
        Assert.InRange(ball.X - mouth.X, -3, 3);
        Assert.InRange(ball.Y - mouth.Y, 0, 2 * 11);
    }

    [Fact]
    public void RunsTheSameWayHeThrew()
    {
        FetchScene scene = new(ClipNames.CatchHigh, dogX: 1500);

        ThrowAndWaitForTheCatch(scene);

        Assert.Equal(Facing.Left, scene.Turning.Facing);
        Assert.True(scene.Position.X < 1500);
    }

    [Fact]
    public void RunsAtHisOwnPaceTowardTheBallFirstAndAdjustsLater()
    {
        FetchScene scene = new(ClipNames.CatchLow, dogX: 200);
        scene.Ball.Throw(new Coordinates(1500, Floor), Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);
        scene.LetTheBallComeToRest();
        Fling(scene, new Coordinates(1500, Floor));

        scene.FramesUntil(() => scene.Ball.IsWithRonda);

        Assert.Equal(Facing.Right, scene.Turning.Facing);
        List<int> runSteps = [.. scene.Track.Zip(scene.Track.Skip(1)).Where(pair => pair.First.Clip == ClipNames.RunLoop).Select(pair => pair.Second.X - pair.First.X)];
        Assert.True(runSteps.Count >= 3 * 8);
        Assert.All(runSteps[..8], step => Assert.Equal(28, step));
        Assert.Contains(runSteps, step => step != 28);
        Assert.InRange(scene.BallOnTheCatchFrame!.X - scene.MouthOnTheCatchFrame!.X, -3, 3);
    }

    [Fact]
    public void HoldsItProudlyThenDropsItInFrontOfHim()
    {
        FetchScene scene = new(ClipNames.CatchMid);
        ThrowAndWaitForTheCatch(scene);

        scene.FramesUntil(() => scene.Pet.State == PetState.Idle);
        scene.Frames(1);

        Assert.Equal([ClipNames.StartRun, ClipNames.RunLoop, ClipNames.CatchMid, ClipNames.BallHoldLoop, ClipNames.BallHoldLoop, ClipNames.BallDrop, ClipNames.IdleLoop], scene.StartedSinceTheRun);
        Assert.False(scene.Ball.IsWithRonda);
        Assert.False(scene.Ball.IsMoving);
        Assert.Equal(Floor, scene.Ball.Position.Y);
        Assert.InRange(scene.Ball.Center.X - (scene.Position.X + (2 * (96 - 10.3))), -1.5, 1.5);
    }

    [Fact]
    public void FollowsHisMouthWhileHeHoldsIt()
    {
        FetchScene scene = new(ClipNames.CatchMid);
        ThrowAndWaitForTheCatch(scene);

        scene.FramesUntil(() => scene.Player.CurrentClip == ClipNames.BallHoldLoop && scene.Player.CurrentFrame == 3);

        Assert.Equal(new Coordinates(scene.Position.X + (int)Math.Round(2 * (96 - 16.0)), scene.Position.Y + 99), scene.Ball.Center);
    }

    [Fact]
    public void LetsYouHaveItWhenYouTakeItFromHisMouth()
    {
        FetchScene scene = new(ClipNames.CatchMid);
        ThrowAndWaitForTheCatch(scene);
        scene.FramesUntil(() => scene.Player.CurrentClip == ClipNames.BallHoldLoop);

        scene.Ball.Grab(scene.Ball.Center);
        scene.Frames(1);

        Assert.Equal(ClipNames.BallGive, scene.Player.CurrentClip);

        scene.FramesUntil(() => scene.Pet.State == PetState.Idle);

        Assert.True(scene.Ball.IsHeld);
        Assert.DoesNotContain(ClipNames.BallDrop, scene.Started);
        Assert.Equal(FetchScene.Clips.FramesOf(ClipNames.BallGive) - 1, scene.Player.CurrentFrame);
    }

    [Fact]
    public void DropsItWhenYouPickHimUp()
    {
        FetchScene scene = new(ClipNames.CatchMid);
        ThrowAndWaitForTheCatch(scene);
        int throws = scene.Ball.Throws;

        scene.Pet.Handle(PetEvent.DragStarted);
        scene.LetTheBallComeToRest();

        Assert.False(scene.Ball.IsWithRonda);
        Assert.Equal(Floor, scene.Ball.Position.Y);
        Assert.Equal(throws, scene.Ball.Throws);
    }

    [Fact]
    public void StopsRunningWhenYouGrabTheBall()
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Play.Request();
        scene.FramesUntil(() => scene.Player.CurrentClip == ClipNames.StartRun);

        scene.Ball.Grab(scene.Ball.Center);
        scene.FramesUntil(() => scene.Pet.State == PetState.Idle);

        Assert.Equal(ClipNames.StopRun, scene.StartedSinceTheRun.Last());
        Assert.DoesNotContain(ClipNames.CatchLow, scene.Started);
    }

    [Fact]
    public void FetchesTheBallWhereverYouDropIt()
    {
        FetchScene scene = new(ClipNames.CatchMid);
        ThrowAndWaitForTheCatch(scene);
        scene.FramesUntil(() => scene.Pet.State == PetState.Idle);
        scene.Frames(1);
        scene.Started.Clear();

        Fling(scene, new Coordinates(1500, 400));
        scene.FramesUntil(() => scene.Ball.IsWithRonda);

        Assert.Equal(ClipNames.StartRun, scene.Started[0]);
        Assert.InRange(scene.BallOnTheCatchFrame!.X - scene.MouthOnTheCatchFrame!.X, -3, 3);
    }

    [Fact]
    public void PouncesOnABallRightInFrontOfHim()
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Ball.Throw(new Coordinates(1500, Floor), Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);

        Fling(scene, new Coordinates(720, Floor));
        scene.FramesUntil(() => scene.Ball.IsWithRonda);

        Assert.Equal([ClipNames.StartRun, ClipNames.CatchLow], scene.StartedSinceTheRun);
        Assert.Equal(Facing.Right, scene.Turning.Facing);
        Assert.InRange(scene.BallOnTheCatchFrame!.X - scene.MouthOnTheCatchFrame!.X, -3, 3);
    }

    [Fact]
    public void PicksTheBallUpAgainWhenYouNudgeItWhereHeDroppedIt()
    {
        FetchScene scene = new(ClipNames.CatchMid);
        ThrowAndWaitForTheCatch(scene);
        scene.FramesUntil(() => scene.Pet.State == PetState.Idle);
        scene.Frames(1);
        scene.Started.Clear();

        Fling(scene, scene.Ball.Center);
        scene.FramesUntil(() => scene.Ball.IsWithRonda);

        Assert.Equal([ClipNames.StartRun, ClipNames.CatchLow], scene.Started[..2]);
        Assert.InRange(scene.BallOnTheCatchFrame!.X - scene.MouthOnTheCatchFrame!.X, -3, 3);
    }

    [Fact]
    public void GetsABallUnderHim()
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Ball.Throw(new Coordinates(1500, Floor), Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);

        Fling(scene, new Coordinates(500 + 96, Floor));
        scene.FramesUntil(() => scene.Ball.IsWithRonda);

        Assert.Equal([ClipNames.StartRun, ClipNames.CatchLow], scene.StartedSinceTheRun);
        Assert.Equal(500, scene.Position.X);
    }

    [Fact]
    public void WaitsForHisMenuToClose()
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Menu.Open();

        scene.Ball.Throw(new Coordinates(642, Floor), Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);
        scene.Frames(8);
        Assert.Equal(PetState.Idle, scene.Pet.State);

        scene.Menu.Close();
        scene.Frames(1);
        Assert.Equal(PetState.Fetching, scene.Pet.State);
    }

    [Fact]
    public void StopsWalkingToFetch()
    {
        FetchScene scene = new(ClipNames.CatchLow, dogX: 200, walksAround: true);
        scene.FramesUntil(() => scene.Player.CurrentClip == ClipNames.WalkLoop);

        scene.Ball.Throw(new Coordinates(scene.Position.X + 142, Floor), Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);
        scene.FramesUntil(() => scene.Pet.State == PetState.Fetching);

        List<string> started = scene.Started;
        Assert.True(started.LastIndexOf(ClipNames.StopWalk) < started.LastIndexOf(ClipNames.StartRun));
    }

    [Fact]
    public void JumpsOntoTheNextMonitorToFetchTheBall()
    {
        FetchScene scene = new(ClipNames.CatchLow, dogX: 1000, workAreas: TwoMonitors);
        LeaveTheBallAt(scene, new Coordinates(2700, 1000), LowerMonitorOnTheRight);

        scene.FramesUntil(() => scene.Ball.IsWithRonda);

        List<string> started = [.. scene.Started];
        int jump = started.IndexOf(ClipNames.JumpForward);
        Assert.True(jump > 0);
        Assert.Equal(ClipNames.StopRun, started[jump - 1]);
        Assert.Contains(ClipNames.StartRun, started.Skip(jump));
        Assert.Equal(LowerMonitorOnTheRight, scene.AreaUnderHim);
        Assert.Equal(1080 - 186, scene.Position.Y);
        Assert.InRange(scene.BallOnTheCatchFrame!.X - scene.MouthOnTheCatchFrame!.X, -3, 3);
    }

    [Fact]
    public void TakesOffWithHisFrontPawsAtTheEdgeAndLandsLikeAWanderingJump()
    {
        FetchScene scene = new(ClipNames.CatchLow, dogX: 1000, workAreas: TwoMonitors);
        LeaveTheBallAt(scene, new Coordinates(2700, 1000), LowerMonitorOnTheRight);

        scene.FramesUntil(() => scene.Pet.State == PetState.Idle && scene.Started.Contains(ClipNames.JumpForward));

        List<(string Clip, int Frame, int X)> jump = [.. scene.Track.Where(each => each.Clip == ClipNames.JumpForward)];
        Assert.InRange(jump[0].X, 1797 - 4, 1797);
        Assert.Equal(1917, jump[^1].X);
        Assert.Equal(1080 - 186, scene.Position.Y);
    }

    [Fact]
    public void LeapsStraightAcrossWhenHeIsAlreadyAtTheEdge()
    {
        FetchScene scene = new(ClipNames.CatchLow, dogX: 1797, workAreas: TwoMonitors);
        scene.Turning.Face(Facing.Right);
        LeaveTheBallAt(scene, new Coordinates(2700, 1000), LowerMonitorOnTheRight);
        scene.Started.Clear();

        scene.FramesUntil(() => scene.Ball.IsWithRonda);

        Assert.Equal(ClipNames.JumpForward, scene.Started[0]);
        Assert.Equal(LowerMonitorOnTheRight, scene.AreaUnderHim);
    }

    [Fact]
    public void FollowsABallThatRollsOntoTheNextMonitor()
    {
        FetchScene scene = new(ClipNames.CatchLow, dogX: 900, workAreas: TwoMonitors);
        LeaveTheBallAt(scene, new Coordinates(1600, 900), FetchScene.WorkArea, pushX: 50);

        scene.FramesUntil(() => scene.Ball.IsWithRonda);

        Assert.Contains(ClipNames.JumpForward, scene.Started);
        Assert.Equal(LowerMonitorOnTheRight, scene.AreaUnderHim);
        Assert.InRange(scene.BallOnTheCatchFrame!.X - scene.MouthOnTheCatchFrame!.X, -3, 3);
    }

    [Fact]
    public void StaysOnHisMonitorWhenTheOtherOneIsTooHighToLandOn()
    {
        SpaceWithoutTaskbar higherMonitor = new(1920, 0, 1920, 800);
        FetchScene scene = new(ClipNames.CatchLow, dogX: 1000, workAreas: [FetchScene.WorkArea, higherMonitor]);
        LeaveTheBallAt(scene, new Coordinates(2700, 700), higherMonitor);

        scene.Frames(400);

        Assert.DoesNotContain(ClipNames.JumpForward, scene.Started);
        Assert.Equal(FetchScene.WorkArea, scene.AreaUnderHim);
        Assert.Equal(PetState.Idle, scene.Pet.State);
    }
}
