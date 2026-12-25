using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;
using Core.Tricks;

using Tests.Play;

namespace Tests.Tricks;

public class WallFlipPlannerTests
{
    private static readonly SpaceWithoutTaskbar Screen = FetchScene.WorkArea;
    private static readonly SpaceWithoutTaskbar LeftMonitor = new(-1920, 0, 1920, 1032);
    private static readonly SpaceWithoutTaskbar RightMonitor = new(1920, 0, 1920, 1032);
    private static readonly DogWindowDimensions Window = FetchScene.Window;
    private static readonly RondaSettings Settings = new();
    private static readonly WallFlipPlanner Planner = new(FetchScene.Clips, Settings);

    [Theory]
    [InlineData(192)]
    [InlineData(240)]
    [InlineData(288)]
    public void AlwaysFlipsFromTheSameDistanceAtEveryPlaceAndSize(int size)
    {
        DogWindowDimensions window = new(size, size);
        for (int dogX = 0; dogX <= Screen.Width - size; dogX++)
        {
            AssertFlipsFromTheRightPlace(dogX, Screen, [Screen], window);
            AssertFlipsFromTheRightPlace(dogX, Screen, [Screen, RightMonitor], window);
        }
    }

    [Theory]
    [InlineData(192)]
    [InlineData(288)]
    public void StaysOnATallNarrowScreenWhenHeRunsAwayFirst(int size)
    {
        SpaceWithoutTaskbar narrow = new(0, 0, 1080, 1872);
        DogWindowDimensions window = new(size, size);
        for (int dogX = 0; dogX <= narrow.Width - size; dogX++)
        {
            int turnsAt = AssertFlipsFromTheRightPlace(dogX, narrow, [narrow], window);
            Assert.InRange(turnsAt, -1, narrow.Width - size + 1);
        }
    }

    [Theory]
    [InlineData(100)]
    [InlineData(300)]
    public void RunsAwayFirstWhenTheWallIsTooClose(int room)
    {
        WallFlipPlan plan = Planner.Plan(room, Screen, [Screen], Window)!;

        Assert.Equal(Facing.Left, plan.Wall);
        Assert.Equal([ClipNames.StartRun, ClipNames.RunLoop, ClipNames.StopRun, ClipNames.StartRun], plan.Clips.Take(4));
        Assert.Equal(ClipNames.TrickFlip, plan.Clips[^1]);
        Assert.Single(plan.Clips, ClipNames.StopRun);
    }

    [Fact]
    public void RunsStraightAtTheWallWhenItFits()
    {
        WallFlipPlan plan = Planner.Plan(252 + 480, Screen, [Screen], Window)!;

        Assert.False(plan.RunsAwayFirst);
        Assert.Equal([ClipNames.StartRun, ClipNames.RunLoop, ClipNames.RunLoop, ClipNames.TrickFlip], plan.Clips);
    }

    [Fact]
    public void MirrorsOnTheRight()
    {
        foreach (int room in new[] { 0, 60, 100, 300, 500, 732 })
        {
            WallFlipPlan left = Planner.Plan(room, Screen, [Screen], Window)!;
            WallFlipPlan right = Planner.Plan(Screen.Right - Window.Width - room, Screen, [Screen], Window)!;

            Assert.Equal(left with { Wall = Facing.Right }, right);
        }
    }

    [Fact]
    public void NeverRunsTowardASideWithAMonitor()
    {
        Assert.Equal(Facing.Right, Planner.Plan(300, Screen, [LeftMonitor, Screen], Window)!.Wall);
        Assert.Equal(Facing.Left, Planner.Plan(1500, Screen, [Screen, RightMonitor], Window)!.Wall);
        Assert.Null(Planner.Plan(300, Screen, [LeftMonitor, Screen, RightMonitor], Window));
    }

    private static int AssertFlipsFromTheRightPlace(int dogX, SpaceWithoutTaskbar screen, SpaceWithoutTaskbar[] screens, DogWindowDimensions window)
    {
        WallFlipPlan plan = Planner.Plan(dogX, screen, screens, window)!;
        int x = dogX;
        if (plan.RunsAwayFirst)
        {
            Assert.InRange(plan.AwayStretch, Settings.RunStretchMin, Settings.RunStretchMax);
            double away = (RunDistance(plan.AwayLoops) * plan.AwayStretch) + FetchScene.Clips.DistanceOf(ClipNames.StopRun);
            x -= plan.Wall.Sign() * window.ToScreen(away);
        }

        int turnsAt = x;
        double stretch = Planner.RunUpStretch(plan.RunUpLoops, x, plan.Wall, screen, window);
        Assert.InRange(stretch, Settings.RunStretchMin, Settings.RunStretchMax);
        x += plan.Wall.Sign() * window.ToScreen(RunDistance(plan.RunUpLoops) * stretch);
        Assert.Equal(window.ToScreen(SpriteFacts.FlipStartsFromEdge), screen.RoomToward(plan.Wall, x, window));
        return turnsAt;
    }

    private static double RunDistance(int loops)
    {
        return FetchScene.Clips.DistanceOf(ClipNames.StartRun) + (loops * FetchScene.Clips.DistanceOf(ClipNames.RunLoop));
    }
}
