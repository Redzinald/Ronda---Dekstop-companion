using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Core.Rope;

public class RopeWalks(ClipCatalog clips, Turning turning)
{
    private double TrotCycle => clips.DistanceOf(ClipNames.RopeTrotLoop);

    private double TrotStop => clips.DistanceOf(ClipNames.RopeTrotStop);

    private int FirstInJaws => Enumerable.Range(0, clips.FramesOf(ClipNames.RopePick)).First(frame => clips.RopePointOf(ClipNames.RopePick, frame) is not null);

    public RopeWalk? ToOffer(int cursorX, double furtherThan, Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions window)
    {
        if (Math.Abs(DistanceToOffer(cursorX, turning.Facing, dog, home, window)) <= furtherThan)
        {
            return null;
        }

        Facing facing = cursorX < window.CenterOf(dog).X ? Facing.Left : Facing.Right;
        double distance = DistanceToOffer(cursorX, facing, dog, home, window);
        double shortest = clips.DistanceOf(ClipNames.RopeTrotStart) + TrotStop;
        double room = home.RoomToward(facing, dog.X, window) / window.Scale;
        if (distance > furtherThan && room >= shortest)
        {
            return new RopeWalk(facing, [ClipNames.RopeTrotStart, .. Trots(distance - shortest, room - shortest), ClipNames.RopeTrotStop]);
        }

        return facing == turning.Facing ? null : new RopeWalk(facing, []);
    }

    public int TrotsLeft(int cursorX, Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions window)
    {
        double distance = DistanceToOffer(cursorX, turning.Facing, dog, home, window);
        double room = home.RoomToward(turning.Facing, dog.X, window) / window.Scale;
        double underway = TrotCycle + TrotStop;
        return Trots(distance - underway, room - underway).Count();
    }

    public RopeWalk? ToMakeRoom(int ropeX, Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions window)
    {
        if (ToPickUp(ropeX, dog, home, window).Stretch >= 0)
        {
            return null;
        }

        Facing nearest = ropeX < window.CenterOf(dog).X ? Facing.Left : Facing.Right;
        foreach (Facing facing in new[] { nearest, nearest.Opposite() })
        {
            double shortest = clips.DistanceOf(ClipNames.StartWalk) + clips.DistanceOf(ClipNames.StopWalk);
            double cycle = clips.DistanceOf(ClipNames.WalkLoop);
            double needed = -DistanceTo(ropeX, clips.RopePointOf(ClipNames.RopePick, FirstInJaws)!.X, facing, dog, home, window);
            int loops = Math.Max(0, (int)Math.Ceiling((needed - shortest) / cycle));
            if (home.RoomToward(facing.Opposite(), dog.X, window) / window.Scale >= shortest + (loops * cycle))
            {
                return new RopeWalk(facing.Opposite(), [ClipNames.StartWalk, .. Enumerable.Repeat(ClipNames.WalkLoop, loops), ClipNames.StopWalk]);
            }
        }

        return null;
    }

    public RopeWalk ToPickUp(int ropeX, Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions window)
    {
        int inJaws = FirstInJaws;
        double mouth = clips.RopePointOf(ClipNames.RopePick, inJaws)!.X;
        double pick = Enumerable.Range(0, inJaws).Sum(frame => clips.MoveOf(ClipNames.RopePick, frame));
        Facing facing = ropeX < window.CenterOf(dog).X ? Facing.Left : Facing.Right;
        double distance = DistanceTo(ropeX, mouth, facing, dog, home, window);
        double start = clips.DistanceOf(ClipNames.StartRun);
        if (distance < start + pick)
        {
            return new RopeWalk(facing, [ClipNames.RopePick], distance / pick);
        }

        double cycle = clips.DistanceOf(ClipNames.RunLoop);
        int loops = (int)Math.Round((distance - start - pick) / cycle);
        IEnumerable<string> running = Enumerable.Repeat(ClipNames.RunLoop, loops);
        return new RopeWalk(facing, [ClipNames.StartRun, .. running, ClipNames.RopePick], distance / (start + (loops * cycle) + pick));
    }

    private IEnumerable<string> Trots(double distance, double room)
    {
        int nearest = (int)Math.Round(distance / TrotCycle);
        int thatFit = (int)Math.Floor(room / TrotCycle);
        return Enumerable.Repeat(ClipNames.RopeTrotLoop, Math.Max(0, Math.Min(nearest, thatFit)));
    }

    private double DistanceToOffer(int cursorX, Facing facing, Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions window)
    {
        return DistanceTo(cursorX, clips.RopePointOf(ClipNames.RopeHoldLoop, 0)!.X, facing, dog, home, window);
    }

    private static double DistanceTo(int x, double mouthInFrame, Facing facing, Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions window)
    {
        int farthest = Math.Max(home.X, home.Right - window.Width);
        int dogX = Math.Clamp(x - window.ToScreen(facing.InFrame(mouthInFrame)), home.X, farthest);
        return facing.Sign() * (dogX - dog.X) / window.Scale;
    }
}
