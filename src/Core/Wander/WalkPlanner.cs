using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Core.Wander;

public class WalkPlanner(ClipCatalog clips, Random random)
{
    public WalkPlan? Plan(WanderHabit habit, Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyList<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        (Facing Facing, int Cycles, SpaceWithoutTaskbar? Beyond) left = WayTo(Facing.Left, position, workArea, workAreas, window);
        (Facing Facing, int Cycles, SpaceWithoutTaskbar? Beyond) right = WayTo(Facing.Right, position, workArea, workAreas, window);
        int reachLeft = left.Beyond is null ? left.Cycles : int.MaxValue;
        int reachRight = right.Beyond is null ? right.Cycles : int.MaxValue;
        if (Math.Max(reachLeft, reachRight) < 1)
        {
            return null;
        }

        bool bothWaysAreLongEnough = Math.Min(reachLeft, reachRight) >= habit.CyclesMin;
        (Facing Facing, int Cycles, SpaceWithoutTaskbar? Beyond) way = bothWaysAreLongEnough
            ? (random.Next(2) == 0 ? right : left)
            : (reachRight > reachLeft ? right : left);
        return PlanAlong(way, habit);
    }

    public WalkPlan? PlanToward(Facing facing, WanderHabit habit, Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyList<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        (Facing Facing, int Cycles, SpaceWithoutTaskbar? Beyond) way = WayTo(facing, position, workArea, workAreas, window);
        return way.Beyond is null && way.Cycles < 1 ? null : PlanAlong(way, habit);
    }

    private WalkPlan PlanAlong((Facing Facing, int Cycles, SpaceWithoutTaskbar? Beyond) way, WanderHabit habit)
    {
        int cycles = random.Next(habit.CyclesMin, habit.CyclesMax + 1);
        if (way.Beyond is null || cycles < way.Cycles)
        {
            return new WalkPlan(way.Facing, Walk(Math.Min(cycles, way.Cycles)));
        }

        List<string> toTheEdge = way.Cycles < 0 ? [] : Walk(way.Cycles);
        return new WalkPlan(way.Facing, [.. toTheEdge, ClipNames.JumpForward], way.Beyond);
    }

    private (Facing Facing, int Cycles, SpaceWithoutTaskbar? Beyond) WayTo(Facing facing, Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyList<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        SpaceWithoutTaskbar? beyond = MonitorBeyond.Edge(workArea, facing, workAreas);
        if (beyond is not null)
        {
            return (facing, CyclesThatFit(JumpTakeOff.RoomToEdge(position.X, facing, workArea, window)), beyond);
        }

        int room = facing == Facing.Left ? position.X - workArea.X : workArea.Right - (position.X + window.Width);
        return (facing, CyclesThatFit(room / window.Scale), null);
    }

    private int CyclesThatFit(double spriteRoom)
    {
        double roomForCycles = spriteRoom - clips.DistanceOf(ClipNames.StartWalk) - clips.DistanceOf(ClipNames.StopWalk);
        return (int)Math.Floor(roomForCycles / clips.DistanceOf(ClipNames.WalkLoop));
    }

    private static List<string> Walk(int cycles)
    {
        return [ClipNames.StartWalk, .. Enumerable.Repeat(ClipNames.WalkLoop, cycles), ClipNames.StopWalk];
    }
}
