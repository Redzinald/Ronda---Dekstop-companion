using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Core.Wander;

public class WalkPlanner(ClipCatalog clips, Random random)
{
    public WalkPlan? Plan(WanderHabit habit, Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        int cyclesLeft = CyclesThatFit(position.X - workArea.X, window);
        int cyclesRight = CyclesThatFit(workArea.Right - (position.X + window.Width), window);
        if (Math.Max(cyclesLeft, cyclesRight) < 1)
        {
            return null;
        }

        bool bothWaysAreLongEnough = Math.Min(cyclesLeft, cyclesRight) >= habit.CyclesMin;
        bool goesRight = bothWaysAreLongEnough ? random.Next(2) == 0 : cyclesRight > cyclesLeft;
        int cycles = random.Next(habit.CyclesMin, habit.CyclesMax + 1);
        return goesRight
            ? new WalkPlan(Facing.Right, Math.Min(cycles, cyclesRight))
            : new WalkPlan(Facing.Left, Math.Min(cycles, cyclesLeft));
    }

    private int CyclesThatFit(int room, DogWindowDimensions window)
    {
        double spriteRoom = room / window.Scale;
        double roomForCycles = spriteRoom - clips.DistanceOf(ClipNames.StartWalk) - clips.DistanceOf(ClipNames.StopWalk);
        return (int)Math.Floor(roomForCycles / clips.DistanceOf(ClipNames.WalkLoop));
    }
}
