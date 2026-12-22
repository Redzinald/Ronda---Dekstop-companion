using Core.Pet;

namespace Core.Ground;

public static class MonitorBeyond
{
    public static SpaceWithoutTaskbar? Edge(SpaceWithoutTaskbar current, Facing direction, IEnumerable<SpaceWithoutTaskbar> workAreas)
    {
        return Find(current, direction, workAreas, other => other.Y < current.Bottom && other.Bottom >= current.Bottom);
    }

    public static SpaceWithoutTaskbar? Edge(SpaceWithoutTaskbar current, Facing direction, IEnumerable<SpaceWithoutTaskbar> workAreas, double top, double bottom)
    {
        return Find(current, direction, workAreas, other => other.Y <= top && other.Bottom >= bottom);
    }

    private static SpaceWithoutTaskbar? Find(SpaceWithoutTaskbar current, Facing direction, IEnumerable<SpaceWithoutTaskbar> workAreas, Func<SpaceWithoutTaskbar, bool> covers)
    {
        int edge = direction == Facing.Left ? current.X : current.Right;
        foreach (SpaceWithoutTaskbar other in workAreas)
        {
            int touchingSide = direction == Facing.Left ? other.Right : other.X;
            if (other != current && touchingSide == edge && covers(other))
            {
                return other;
            }
        }

        return null;
    }
}
