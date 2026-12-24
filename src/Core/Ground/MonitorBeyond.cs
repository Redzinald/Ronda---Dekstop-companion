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

    public static Facing? NearestFreeSide(SpaceWithoutTaskbar current, int dogX, DogWindowDimensions window, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas)
    {
        int leftRoom = current.RoomToward(Facing.Left, dogX, window);
        int rightRoom = current.RoomToward(Facing.Right, dogX, window);
        Facing[] nearestFirst = leftRoom <= rightRoom ? [Facing.Left, Facing.Right] : [Facing.Right, Facing.Left];
        foreach (Facing side in nearestFirst)
        {
            if (Edge(current, side, workAreas) is null)
            {
                return side;
            }
        }

        return null;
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
