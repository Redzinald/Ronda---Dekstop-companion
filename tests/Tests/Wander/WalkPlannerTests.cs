using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Wander;

namespace Tests.Wander;

public class WalkPlannerTests
{
    private const int StartAndStop = 12 * 2;
    private const int Cycle = 32 * 2;

    private static readonly DogWindowDimensions Window = new(192, 192);

    private static readonly ClipCatalog Clips = new(new Dictionary<string, ClipInfo>
    {
        [ClipNames.StartWalk] = new(3, Moves: [1, 2, 3]),
        [ClipNames.WalkLoop] = new(8, Moves: [4, 4, 4, 4, 4, 4, 4, 4]),
        [ClipNames.StopWalk] = new(4, Moves: [3, 2, 1, 0]),
    });

    private static readonly WanderHabit OneToFourCycles = new(TimeSpan.Zero, TimeSpan.Zero, CyclesMin: 1, CyclesMax: 4);
    private static readonly WanderHabit TenToTwentyCycles = new(TimeSpan.Zero, TimeSpan.Zero, CyclesMin: 10, CyclesMax: 20);

    private readonly WalkPlanner _planner = new(Clips, new Random(1));

    private const int LeadingPawFacingLeft = 69;
    private const int LeadingPawFacingRight = 123;

    private static readonly SpaceWithoutTaskbar Main = new(0, 0, 1920, 1032);
    private static readonly SpaceWithoutTaskbar RightMonitor = new(1920, 0, 1920, 1032);
    private static readonly SpaceWithoutTaskbar LeftMonitor = new(-1920, 0, 1920, 1032);

    private List<WalkPlan?> PlanManyTimes(int windowX, SpaceWithoutTaskbar workArea, DogWindowDimensions? window = null, WanderHabit? habit = null, IReadOnlyList<SpaceWithoutTaskbar>? workAreas = null)
    {
        return [.. Enumerable.Range(0, 200).Select(_ => _planner.Plan(habit ?? OneToFourCycles, new Coordinates(windowX, 500), workArea, workAreas ?? [workArea], window ?? Window))];
    }

    private static string[] WalkThenJump(int cycles)
    {
        return [ClipNames.StartWalk, .. Enumerable.Repeat(ClipNames.WalkLoop, cycles), ClipNames.StopWalk, ClipNames.JumpForward];
    }

    [Fact]
    public void WalksOneToFourCyclesEitherWayWhenThereIsRoom()
    {
        List<WalkPlan?> plans = PlanManyTimes(900, new SpaceWithoutTaskbar(0, 0, 1920, 1032));

        int[] cycles = [1, 2, 3, 4];
        Assert.Equal(cycles, plans.Select(plan => plan!.Cycles).Distinct().Order());
        Assert.Contains(plans, plan => plan!.Facing == Facing.Left);
        Assert.Contains(plans, plan => plan!.Facing == Facing.Right);
    }

    [Theory]
    [InlineData(0, Facing.Right)]
    [InlineData(1920 - 192, Facing.Left)]
    [InlineData(-60, Facing.Right)]
    [InlineData(1920 - 100, Facing.Left)]
    public void WalksAwayFromAnEdgeWithNoRoom(int windowX, Facing facing)
    {
        List<WalkPlan?> plans = PlanManyTimes(windowX, new SpaceWithoutTaskbar(0, 0, 1920, 1032));

        Assert.All(plans, plan => Assert.Equal(facing, plan!.Facing));
    }

    [Theory]
    [InlineData(StartAndStop + (2 * Cycle), 2)]
    [InlineData(StartAndStop + (2 * Cycle) - 1, 1)]
    public void ShortensTheWalkToTheRoomThereIs(int room, int mostCycles)
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 192 + room, 1032);

        List<WalkPlan?> plans = PlanManyTimes(0, workArea);

        Assert.Equal(mostCycles, plans.Max(plan => plan!.Cycles));
    }

    [Fact]
    public void GoesTheWayWithRoomForALongWalk()
    {
        int roomForNineCycles = StartAndStop + (9 * Cycle);
        SpaceWithoutTaskbar workArea = new(0, 0, 1920, 1032);

        List<WalkPlan?> plans = PlanManyTimes(roomForNineCycles, workArea, habit: TenToTwentyCycles);

        Assert.All(plans, plan => Assert.Equal(Facing.Right, plan!.Facing));
        Assert.All(plans, plan => Assert.InRange(plan!.Cycles, 10, 20));
    }

    [Fact]
    public void TakesTheLongestWalkThereIsWhenNeitherWayIsLongEnough()
    {
        int roomForFiveCycles = StartAndStop + (5 * Cycle);
        int roomForSixCycles = StartAndStop + (6 * Cycle);
        SpaceWithoutTaskbar workArea = new(0, 0, roomForFiveCycles + 192 + roomForSixCycles, 1032);

        List<WalkPlan?> plans = PlanManyTimes(roomForFiveCycles, workArea, habit: TenToTwentyCycles);

        Assert.All(plans, plan => Assert.Equal((Facing.Right, 6), (plan!.Facing, plan.Cycles)));
    }

    [Fact]
    public void StaysWhenThereIsNoRoomEitherWay()
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 192 + StartAndStop + Cycle - 1, 1032);

        Assert.All(PlanManyTimes(0, workArea), Assert.Null);
    }

    [Fact]
    public void StaysOnItsOwnMonitor()
    {
        SpaceWithoutTaskbar leftMonitor = new(-1920, 0, 1920, 1032);

        Assert.All(PlanManyTimes(-192, leftMonitor), plan => Assert.Equal(Facing.Left, plan!.Facing));
        Assert.All(PlanManyTimes(-1920, leftMonitor), plan => Assert.Equal(Facing.Right, plan!.Facing));
    }

    [Fact]
    public void NeedsMoreRoomAtHigherDisplayScaling()
    {
        DogWindowDimensions windowAt150Percent = new(288, 288);
        SpaceWithoutTaskbar workArea = new(0, 0, 288 + StartAndStop + Cycle, 1032);

        Assert.All(PlanManyTimes(0, workArea, windowAt150Percent), Assert.Null);
    }

    [Fact]
    public void JumpsOntoTheNextMonitorWhenTheWalkReachesTheEdge()
    {
        int x = 1920 - (StartAndStop + (2 * Cycle) + 10) - LeadingPawFacingRight;

        List<WalkPlan> right = [.. PlanManyTimes(x, Main, workAreas: [Main, RightMonitor]).Where(plan => plan!.Facing == Facing.Right).Select(plan => plan!)];

        List<WalkPlan> jumps = [.. right.Where(plan => plan.JumpsOnto is not null)];
        Assert.NotEmpty(jumps);
        Assert.All(jumps, plan => Assert.Equal(WalkThenJump(2), plan.Clips));
        Assert.All(jumps, plan => Assert.Equal(RightMonitor, plan.JumpsOnto));
        Assert.All(right.Except(jumps), plan => Assert.Equal(1, plan.Cycles));
        Assert.Contains(right, plan => plan.JumpsOnto is null);
    }

    [Fact]
    public void JumpsStraightAwayWhenHisFrontPawsAreAtTheEdge()
    {
        int x = 1920 - 10 - LeadingPawFacingRight;

        List<WalkPlan> right = [.. PlanManyTimes(x, Main, workAreas: [Main, RightMonitor]).Where(plan => plan!.Facing == Facing.Right).Select(plan => plan!)];

        Assert.NotEmpty(right);
        Assert.All(right, plan => Assert.Equal([ClipNames.JumpForward], plan.Clips));
    }

    [Fact]
    public void JumpsOntoTheMonitorOnTheLeftToo()
    {
        int x = 10 - LeadingPawFacingLeft;

        List<WalkPlan> left = [.. PlanManyTimes(x, Main, workAreas: [LeftMonitor, Main]).Where(plan => plan!.Facing == Facing.Left).Select(plan => plan!)];

        Assert.NotEmpty(left);
        Assert.All(left, plan => Assert.Equal([ClipNames.JumpForward], plan.Clips));
        Assert.All(left, plan => Assert.Equal(LeftMonitor, plan.JumpsOnto));
    }

    [Fact]
    public void HeadsForTheNextMonitorWhenTheOtherWayIsShort()
    {
        SpaceWithoutTaskbar narrow = new(1400, 0, 520, 1032);

        List<WalkPlan?> plans = PlanManyTimes(1920 - 192, narrow, habit: TenToTwentyCycles, workAreas: [narrow, RightMonitor]);

        Assert.All(plans, plan => Assert.Equal(Facing.Right, plan!.Facing));
        Assert.All(plans, plan => Assert.Equal(WalkThenJump(0), plan!.Clips));
    }

    [Fact]
    public void TurnsBackWhenTheMonitorBeyondMissesHisFloor()
    {
        SpaceWithoutTaskbar higherFloor = new(1920, 0, 1920, 1000);

        List<WalkPlan?> plans = PlanManyTimes(1920 - 192, Main, workAreas: [Main, higherFloor]);

        Assert.All(plans, plan => Assert.Equal(Facing.Left, plan!.Facing));
        Assert.All(plans, plan => Assert.Null(plan!.JumpsOnto));
    }
}
