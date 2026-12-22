using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Play;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Play;

public class CatchPlannerTests
{
    private static readonly SpaceWithoutTaskbar WorkArea = new(0, 0, 1920, 1032);
    private static readonly DogWindowDimensions Window = new(192, 192);
    private static readonly ClipCatalog Clips = ClipCatalog.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Animation", "ronda_anim.json")));
    private const int StandingTop = 1032 - 186;
    private const double RestingBallY = 1032 - 9;
    private const int Frames = 96;

    private readonly RondaSettings _settings = new();
    private readonly CatchPlanner _planner;

    public CatchPlannerTests()
    {
        _planner = new CatchPlanner(Clips, _settings);
    }

    private static List<BallPoint> RestingAt(double x)
    {
        return [.. Enumerable.Repeat(new BallPoint(x, RestingBallY), Frames)];
    }

    private BallPoint MouthOnTheCatchFrame(CatchPlan plan, Coordinates dog, bool fromStandstill = true)
    {
        Stride stride = new(Clips);
        stride.Begin(dog.X, plan.Facing);
        List<string> chase = [.. Enumerable.Repeat(ClipNames.RunLoop, plan.Loops), plan.Catch];
        if (fromStandstill)
        {
            chase.Insert(0, ClipNames.StartRun);
        }

        foreach (string clip in chase)
        {
            int frames = clip == plan.Catch ? Clips.CatchFrameOf(clip)!.Value + 1 : Clips.FramesOf(clip);
            for (int frame = 0; frame < frames; frame++)
            {
                stride.Step(clip, frame, plan.Stretch);
            }
        }

        Coordinates there = dog with { X = stride.XAfter(stride.Moved, Window) };
        return _planner.MouthAt(plan.Catch, Clips.CatchFrameOf(plan.Catch)!.Value, there, plan.Facing, Window)!;
    }

    [Fact]
    public void PicksABallUpFromTheGroundWhereItRests()
    {
        Coordinates dog = new(500, StandingTop);

        CatchPlan plan = _planner.Plan(RestingAt(1100), dog, Window, WorkArea)!;
        BallPoint mouth = MouthOnTheCatchFrame(plan, dog);

        Assert.Equal(ClipNames.CatchLow, plan.Catch);
        Assert.Equal(Facing.Right, plan.Facing);
        Assert.InRange(plan.Stretch, _settings.RunStretchMin, _settings.RunStretchMax);
        Assert.InRange(mouth.X - 1100, -1.5, 1.5);
        Assert.True(mouth.Y < RestingBallY);
    }

    [Fact]
    public void TurnsAroundForABallBehindHim()
    {
        Coordinates dog = new(1200, StandingTop);

        CatchPlan plan = _planner.Plan(RestingAt(400), dog, Window, WorkArea)!;
        BallPoint mouth = MouthOnTheCatchFrame(plan, dog);

        Assert.Equal(Facing.Left, plan.Facing);
        Assert.InRange(mouth.X - 400, -1.5, 1.5);
    }

    [Fact]
    public void TakesTheFewestStridesThatReachIt()
    {
        Coordinates dog = new(200, StandingTop);

        CatchPlan near = _planner.Plan(RestingAt(700), dog, Window, WorkArea)!;
        CatchPlan far = _planner.Plan(RestingAt(1500), dog, Window, WorkArea)!;

        Assert.Equal(1, near.Loops);
        Assert.True(far.Loops > near.Loops);
        Assert.Equal(Clips.FramesOf(ClipNames.StartRun) + (far.Loops * Clips.FramesOf(ClipNames.RunLoop)) + Clips.CatchFrameOf(ClipNames.CatchLow), far.Frame);
    }

    [Theory]
    [InlineData(700)]
    [InlineData(760)]
    public void PouncesOnABallRightInFrontOfHim(double ballX)
    {
        Coordinates dog = new(500, StandingTop);

        CatchPlan plan = _planner.Plan(RestingAt(ballX), dog, Window, WorkArea)!;
        BallPoint mouth = MouthOnTheCatchFrame(plan, dog);

        Assert.Equal(0, plan.Loops);
        Assert.Equal(ClipNames.CatchLow, plan.Catch);
        Assert.Equal(Facing.Right, plan.Facing);
        Assert.InRange(mouth.X - ballX, -1.5, 1.5);
    }

    [Theory]
    [InlineData(800)]
    [InlineData(860)]
    [InlineData(900)]
    [InlineData(1000)]
    [InlineData(1080)]
    [InlineData(1200)]
    public void ReachesABallAtAnyDistanceWithoutAGap(double ballX)
    {
        Coordinates dog = new(500, StandingTop);

        CatchPlan plan = _planner.Plan(RestingAt(ballX), dog, Window, WorkArea)!;
        BallPoint mouth = MouthOnTheCatchFrame(plan, dog);

        Assert.InRange(mouth.X - ballX, -1.5, 1.5);
    }

    [Fact]
    public void GetsABallLyingUnderHimByPouncingOnTheSpot()
    {
        Coordinates dog = new(500, StandingTop);
        double underHim = 500 + 96;

        CatchPlan? exactly = _planner.Plan(RestingAt(underHim), dog, Window, WorkArea);
        CatchPlan plan = _planner.Plan(RestingAt(underHim), dog, Window, WorkArea, snap: true)!;

        Assert.Null(exactly);
        Assert.Equal(0, plan.Loops);
        Assert.Equal(0, plan.Stretch);
    }

    [Fact]
    public void GetsABallAgainstTheWallWithoutRunningOffTheScreen()
    {
        Coordinates dog = new(1450, StandingTop);
        double againstTheWall = 1920 - 9;

        CatchPlan? exactly = _planner.Plan(RestingAt(againstTheWall), dog, Window, WorkArea);
        CatchPlan plan = _planner.Plan(RestingAt(againstTheWall), dog, Window, WorkArea, snap: true)!;
        BallPoint mouth = MouthOnTheCatchFrame(plan, dog);
        double end = dog.X + (2 * plan.Stretch * (Clips.DistanceOf(ClipNames.StartRun) + (plan.Loops * Clips.DistanceOf(ClipNames.RunLoop)) + Clips.DistanceOf(plan.Catch)));

        Assert.Null(exactly);
        Assert.True(end + 192 <= 1920.5);
        Assert.InRange(againstTheWall - mouth.X, 0, 2 * _settings.CatchReach);
    }

    [Fact]
    public void WontCatchABallBetweenHisHeadAndTheGround()
    {
        Coordinates dog = new(500, StandingTop);
        double betweenHeadAndGround = StandingTop + (2 * 65);

        Assert.Null(_planner.Plan([.. Enumerable.Repeat(new BallPoint(1100, betweenHeadAndGround), Frames)], dog, Window, WorkArea));
    }

    [Fact]
    public void KeepsRunningTheWayHeIsRunning()
    {
        Coordinates dog = new(500, StandingTop);

        CatchPlan? behind = _planner.Plan(RestingAt(1100), dog, Window, WorkArea, Facing.Left);
        CatchPlan ahead = _planner.Plan(RestingAt(1100), dog, Window, WorkArea, Facing.Right)!;
        BallPoint mouth = MouthOnTheCatchFrame(ahead, dog, fromStandstill: false);

        Assert.Null(behind);
        Assert.Equal((ahead.Loops * Clips.FramesOf(ClipNames.RunLoop)) + Clips.CatchFrameOf(ClipNames.CatchLow), ahead.Frame);
        Assert.InRange(mouth.X - 1100, -1.5, 1.5);
    }

    [Theory]
    [InlineData(ClipNames.CatchHigh, 20)]
    [InlineData(ClipNames.CatchMid, 11)]
    public void CatchesAnAimedThrowInTheAirAtItsOwnHeight(string catchClip, int catchOnFrame)
    {
        FakeTimeProvider time = new();
        Ball ball = new(time, _settings);
        Coordinates dog = new(500, StandingTop);
        CatchAim aim = _planner.AimFor(catchClip, dog, Facing.Right, 1, Window, WorkArea)!;
        ball.ThrowTo(new Coordinates(500 + 142, 1032 - 18), aim.Target, aim.In, WorkArea, Window.Scale);

        CatchPlan plan = _planner.Plan(ball.Predict([WorkArea], _planner.FrameDuration, Frames), dog, Window, WorkArea)!;

        Assert.Equal(catchClip, plan.Catch);
        Assert.Equal(Facing.Right, plan.Facing);
        Assert.Equal(1, plan.Loops);
        Assert.Equal(catchOnFrame, plan.Frame);
        Assert.InRange(plan.Stretch, 0.98, 1.02);
        Assert.Equal(_planner.FrameDuration * catchOnFrame, aim.In);
    }

    [Theory]
    [InlineData(0.85)]
    [InlineData(1.2)]
    public void AThrowAimedForAStrideIsCaughtWithThatStrideOnceHeIsRunning(double stride)
    {
        FakeTimeProvider time = new();
        Ball ball = new(time, _settings);
        Coordinates dog = new(500, StandingTop);
        CatchAim aim = _planner.AimFor(ClipNames.CatchHigh, dog, Facing.Right, stride, Window, WorkArea)!;
        ball.ThrowTo(new Coordinates(500 + 142, 1032 - 18), aim.Target, aim.In, WorkArea, Window.Scale);
        int startRun = Clips.FramesOf(ClipNames.StartRun);
        Coordinates running = dog with { X = dog.X + Window.ToScreen(Clips.DistanceOf(ClipNames.StartRun)) };

        List<BallPoint> fromHere = [.. ball.Predict([WorkArea], _planner.FrameDuration, Frames).Skip(startRun)];
        CatchPlan plan = _planner.Plan(fromHere, running, Window, WorkArea, Facing.Right, mostStrides: 3)!;

        Assert.Equal(ClipNames.CatchHigh, plan.Catch);
        Assert.Equal(1, plan.Loops);
        Assert.InRange(plan.Stretch, stride - 0.01, stride + 0.01);
    }

    [Fact]
    public void LooksNoFurtherAheadThanItIsAllowed()
    {
        Coordinates dog = new(200, StandingTop);

        Assert.NotNull(_planner.Plan(RestingAt(1500), dog, Window, WorkArea, Facing.Right));
        Assert.Null(_planner.Plan(RestingAt(1500), dog, Window, WorkArea, Facing.Right, mostStrides: 3));
        Assert.NotNull(_planner.Plan(RestingAt(800), dog, Window, WorkArea, Facing.Right, mostStrides: 3));
    }

    [Fact]
    public void KnowsWhetherTheBallIsStillAheadOfHisMouth()
    {
        Coordinates dog = new(500, StandingTop);

        Assert.True(_planner.IsAhead(new BallPoint(700, RestingBallY), dog, Facing.Right, Window));
        Assert.False(_planner.IsAhead(new BallPoint(600, RestingBallY), dog, Facing.Right, Window));
        Assert.True(_planner.IsAhead(new BallPoint(500, RestingBallY), dog, Facing.Left, Window));
        Assert.False(_planner.IsAhead(new BallPoint(560, RestingBallY), dog, Facing.Left, Window));
    }

    [Fact]
    public void PicksUpAnOrdinaryThrowFromTheGround()
    {
        FakeTimeProvider time = new();
        Ball ball = new(time, _settings);
        Coordinates dog = new(500, StandingTop);
        ball.Throw(new Coordinates(500 + 142, 1032 - 18), Facing.Right, WorkArea, Window.Scale);

        CatchPlan plan = _planner.Plan(ball.Predict([WorkArea], _planner.FrameDuration, Frames), dog, Window, WorkArea)!;

        Assert.Equal(ClipNames.CatchLow, plan.Catch);
        Assert.Equal(Facing.Right, plan.Facing);
    }

    [Fact]
    public void AimsOnlyWhereHeHasRoomToRunAndLand()
    {
        Coordinates nearTheRightEdge = new(1400, StandingTop);

        Assert.Null(_planner.AimFor(ClipNames.CatchHigh, nearTheRightEdge, Facing.Right, 1, Window, WorkArea));
        Assert.NotNull(_planner.AimFor(ClipNames.CatchMid, nearTheRightEdge, Facing.Right, 1, Window, WorkArea));
    }
}
