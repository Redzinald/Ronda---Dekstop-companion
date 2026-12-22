using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Play;
using Core.Settings;
using Core.Wander;

namespace Tests.Play;

public class EdgeRunPlannerTests
{
    private static readonly SpaceWithoutTaskbar Left = FetchScene.WorkArea;
    private static readonly SpaceWithoutTaskbar Right = new(1920, 0, 1920, 1080);
    private static readonly SpaceWithoutTaskbar[] Both = [Left, Right];
    private static readonly DogWindowDimensions Window = FetchScene.Window;
    private static readonly RondaSettings Settings = new();
    private static readonly EdgeRunPlanner Planner = new(FetchScene.Clips, Settings);

    private static EdgeRun RunFrom(int dogX, bool running = false)
    {
        return Planner.Plan(new Coordinates(dogX, FetchScene.StandingTop), Facing.Right, running, Left, Both, Window)!;
    }

    private static double RoomLeftAtTheJump(EdgeRun run, int dogX, bool running = false)
    {
        Stride stride = new(FetchScene.Clips);
        stride.Begin(dogX, run.Facing);
        IEnumerable<string> clips = running ? [ClipNames.RunLoop, .. run.Clips] : run.Clips;
        foreach (string clip in clips.TakeWhile(clip => clip != ClipNames.JumpForward))
        {
            for (int frame = 0; frame < FetchScene.Clips.FramesOf(clip); frame++)
            {
                stride.Step(clip, frame, clip == ClipNames.StopRun ? 1 : run.Stretch);
            }
        }

        stride.Step(ClipNames.JumpForward, 0, 1);
        return JumpTakeOff.RoomToEdge(stride.XAfter(stride.Moved, Window), run.Facing, Left, Window);
    }

    [Theory]
    [InlineData(300)]
    [InlineData(900)]
    [InlineData(1300)]
    [InlineData(1500)]
    public void RunsSoHisFrontPawsStopRightAtTheEdge(int dogX)
    {
        EdgeRun run = RunFrom(dogX);

        Assert.Equal([ClipNames.StartRun], run.Clips.Take(1));
        Assert.Equal([ClipNames.StopRun, ClipNames.JumpForward], run.Clips.TakeLast(2));
        Assert.InRange(run.Stretch, Settings.RunStretchMin, Settings.RunStretchMax);
        Assert.InRange(RoomLeftAtTheJump(run, dogX), 0, 1);
    }

    [Fact]
    public void LeapsStraightFromWhereHeStandsWithHisPawsAtTheEdge()
    {
        Assert.Equal([ClipNames.JumpForward], RunFrom(1797).Clips);
    }

    [Fact]
    public void DashesAndLeapsTheRestWhenTheEdgeIsTooCloseForAStride()
    {
        EdgeRun run = RunFrom(1650);

        Assert.Equal([ClipNames.StartRun, ClipNames.StopRun, ClipNames.JumpForward], run.Clips);
        Assert.InRange(RoomLeftAtTheJump(run, 1650), 0, 40);
    }

    [Fact]
    public void NeverRunsPastTheEdgeAndLeavesTheLeapLittleToMakeUp()
    {
        for (int dogX = 200; dogX <= 1797; dogX += 7)
        {
            EdgeRun run = RunFrom(dogX);

            Assert.InRange(RoomLeftAtTheJump(run, dogX), -0.5, 72);
        }
    }

    [Theory]
    [InlineData(800)]
    [InlineData(1400)]
    public void FinishesTheStrideHeIsInWhenAlreadyRunning(int dogX)
    {
        EdgeRun run = RunFrom(dogX, running: true);

        Assert.DoesNotContain(ClipNames.StartRun, run.Clips);
        Assert.Equal([ClipNames.StopRun, ClipNames.JumpForward], run.Clips.TakeLast(2));
        Assert.InRange(RoomLeftAtTheJump(run, dogX, running: true), 0, 40);
    }

    [Fact]
    public void KnowsWhenHeLands()
    {
        EdgeRun run = RunFrom(900);

        Assert.Equal(run.Clips.Sum(FetchScene.Clips.FramesOf), run.Frames);
        Assert.Equal(Right, run.Onto);
    }

    [Fact]
    public void HasNowhereToJumpWithoutAMonitorBeyond()
    {
        Coordinates dog = new(900, FetchScene.StandingTop);

        Assert.Null(Planner.Plan(dog, Facing.Right, false, Left, [Left], Window));
        Assert.Null(Planner.Plan(dog, Facing.Left, false, Left, Both, Window));
    }
}
