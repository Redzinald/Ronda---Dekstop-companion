using Core.Ground;
using Core.Pet;

namespace Core.Wander;

public static class MonitorBeyond
{
    public static SpaceWithoutTaskbar? Edge(SpaceWithoutTaskbar current, Facing direction, IEnumerable<SpaceWithoutTaskbar> workAreas)
    {
        int edge = direction == Facing.Left ? current.X : current.Right;
        int floor = current.Bottom;
        foreach (SpaceWithoutTaskbar other in workAreas)
        {
            int touchingSide = direction == Facing.Left ? other.Right : other.X;
            if (other != current && touchingSide == edge && other.Y < floor && other.Bottom >= floor)
            {
                return other;
            }
        }

        return null;
    }
}