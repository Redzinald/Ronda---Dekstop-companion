using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Wander;

namespace Core.Attention;

public class WalkToSpot(ClipCatalog clips, Turning turning)
{
    private double Cycle => clips.DistanceOf(ClipNames.WalkLoop);

    private double Stop => clips.DistanceOf(ClipNames.StopWalk);

    public WalkPlan? PlanTo(int x, double furtherThan, Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        int spot = Math.Clamp(x, workArea.X, workArea.Right);
        Facing facing = spot < window.CenterOf(position).X ? Facing.Left : Facing.Right;
        double distance = DistanceTo(spot, facing, position, window);
        double shortest = clips.DistanceOf(ClipNames.StartWalk) + Stop;
        double room = RoomAhead(facing, position, workArea, window);
        double shortestThatHelps = distance - shortest > Cycle / 2 ? shortest + Cycle : shortest;
        if (distance <= furtherThan || room < shortestThatHelps)
        {
            return null;
        }

        return new WalkPlan(facing, [ClipNames.StartWalk, .. Cycles(distance - shortest, room - shortest), ClipNames.StopWalk]);
    }

    public IReadOnlyList<string> RestOfTheWalkTo(int x, Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        int spot = Math.Clamp(x, workArea.X, workArea.Right);
        double underway = Cycle + Stop;
        double distance = DistanceTo(spot, turning.Facing, position, window);
        double room = RoomAhead(turning.Facing, position, workArea, window);
        return [.. Cycles(distance - underway, room - underway), ClipNames.StopWalk];
    }

    private IEnumerable<string> Cycles(double distance, double room)
    {
        int nearest = (int)Math.Round(distance / Cycle);
        int thatFit = (int)Math.Floor(room / Cycle);
        return Enumerable.Repeat(ClipNames.WalkLoop, Math.Max(0, Math.Min(nearest, thatFit)));
    }

    private static double DistanceTo(int spot, Facing facing, Coordinates position, DogWindowDimensions window)
    {
        int toTheRight = spot - window.CenterOf(position).X;
        return (facing == Facing.Left ? -toTheRight : toTheRight) / window.Scale;
    }

    private static double RoomAhead(Facing facing, Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        int room = facing == Facing.Left ? position.X - workArea.X : workArea.Right - position.X - window.Width;
        return room / window.Scale;
    }
}
