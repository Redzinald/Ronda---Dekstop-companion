using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Core.Duck;

public class DuckWalks(ClipCatalog clips, RondaSettings settings)
{
    private double DiveColumn { get; } = clips.DuckPointOf(ClipNames.DuckDive, clips.CatchFrameOf(ClipNames.DuckDive)!.Value)!.X;

    private double PickColumn { get; } = clips.DuckPointOf(ClipNames.DuckPick, clips.CatchFrameOf(ClipNames.DuckPick)!.Value)!.X;

    private double PickReach { get; } = Enumerable.Range(0, clips.CatchFrameOf(ClipNames.DuckPick)!.Value).Sum(frame => clips.MoveOf(ClipNames.DuckPick, frame));

    private double DiveLength { get; } = clips.DistanceOf(ClipNames.DuckDive);

    public DuckWalk ToWhereItStops(double duckX, Coordinates dog, DogWindowDimensions window)
    {
        Facing facing = Toward(duckX, dog, window);
        double distance = Distance(duckX, DiveColumn, facing, dog, window);
        return distance > settings.DuckRunsPast
            ? Run(facing, distance - settings.DuckStopsShort)
            : new DuckWalk(facing, []);
    }

    public DuckWalk? ToSniff(double duckX, Coordinates dog, DogWindowDimensions window)
    {
        if (FacingWithin(0, duckX, settings.DuckSniffColumn, dog, window) is not { } facing)
        {
            return null;
        }

        double distance = Distance(duckX, settings.DuckSniffColumn, facing, dog, window);
        return distance < settings.DuckStepsFrom
            ? new DuckWalk(facing, [])
            : Cover(facing, distance, ClipNames.StartWalk, ClipNames.WalkLoop, ClipNames.StopWalk);
    }

    public DuckWalk? ToPounce(double duckX, DuckApproach approach, bool isCrouched, bool wiggles, Coordinates dog, DogWindowDimensions window)
    {
        if (FacingWithin(DiveColumn - PickColumn, duckX, DiveColumn, dog, window) is not { } facing)
        {
            return null;
        }

        double distance = Distance(duckX, DiveColumn, facing, dog, window);
        if (approach == DuckApproach.RunAndGrab)
        {
            return RunAndPick(duckX, facing, dog, window);
        }

        if (distance > settings.DuckRunsPast)
        {
            return Run(facing, distance - settings.DuckRunsTo);
        }

        if (distance < settings.DuckPickWithin)
        {
            return Pick(duckX, facing, dog, window);
        }

        double cycle = clips.DistanceOf(ClipNames.DuckStalkLoop);
        double stalk = distance - DiveLength;
        bool divesFromHere = approach != DuckApproach.Stalk && distance <= DiveLength * settings.DuckDiveMost;
        int loops = divesFromHere ? 0 : Math.Max(0, (int)Math.Round(stalk / cycle));
        string[] crouch = isCrouched || divesFromHere ? [] : [ClipNames.DuckStalkStart];
        string[] wiggle = wiggles ? [ClipNames.DuckWiggle] : [];
        return new DuckWalk(facing, [.. crouch, .. Enumerable.Repeat(ClipNames.DuckStalkLoop, loops), .. wiggle, ClipNames.DuckDive], loops > 0 ? stalk / (loops * cycle) : 1);
    }

    public DuckWalk? ToMakeRoom(double duckX, Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions window)
    {
        Facing nearest = Toward(duckX, dog, window);
        foreach (Facing facing in new[] { nearest, nearest.Opposite() })
        {
            double distance = Distance(duckX, DiveColumn, facing, dog, window);
            double room = home.RoomToward(facing.Opposite(), dog.X, window) / window.Scale;
            double away = Math.Min(room, DiveLength - distance);
            if (away >= settings.DuckStepsFrom && distance + away >= settings.DuckPickWithin)
            {
                return Cover(facing.Opposite(), away, ClipNames.StartWalk, ClipNames.WalkLoop, ClipNames.StopWalk);
            }
        }

        return null;
    }

    public DuckWalk PickOnTheSpot(double duckX, Coordinates dog, DogWindowDimensions window)
    {
        return Pick(duckX, Toward(duckX, dog, window), dog, window);
    }

    public double DiveStretch(double duckX, Facing facing, Coordinates dog, DogWindowDimensions window)
    {
        return Math.Clamp(Distance(duckX, DiveColumn, facing, dog, window) / DiveLength, settings.DuckDiveLeast, settings.DuckDiveMost);
    }

    private static Facing Toward(double duckX, Coordinates dog, DogWindowDimensions window)
    {
        return duckX * window.Scale < window.CenterOf(dog).X ? Facing.Left : Facing.Right;
    }

    private static Facing? FacingWithin(double pastIt, double duckX, double column, Coordinates dog, DogWindowDimensions window)
    {
        Facing nearest = Toward(duckX, dog, window);
        return Distance(duckX, column, nearest, dog, window) >= -pastIt ? nearest
            : Distance(duckX, column, nearest.Opposite(), dog, window) >= -pastIt ? nearest.Opposite()
            : null;
    }

    private static double Distance(double x, double column, Facing facing, Coordinates dog, DogWindowDimensions window)
    {
        return facing.Sign() * (x - (dog.X / window.Scale) - facing.InFrame(column));
    }

    private DuckWalk Pick(double duckX, Facing facing, Coordinates dog, DogWindowDimensions window)
    {
        double distance = Distance(duckX, PickColumn, facing, dog, window);
        return new DuckWalk(facing, [ClipNames.DuckPick], Math.Max(0, distance) / PickReach);
    }

    private DuckWalk RunAndPick(double duckX, Facing facing, Coordinates dog, DogWindowDimensions window)
    {
        double distance = Distance(duckX, PickColumn, facing, dog, window);
        double ends = clips.DistanceOf(ClipNames.StartRun) + PickReach;
        if (distance < ends)
        {
            return Pick(duckX, facing, dog, window);
        }

        double cycle = clips.DistanceOf(ClipNames.RunLoop);
        int loops = LoopsFor(distance, ends, cycle);
        return new DuckWalk(facing, [ClipNames.StartRun, .. Enumerable.Repeat(ClipNames.RunLoop, loops), ClipNames.DuckPick], distance / (ends + (loops * cycle)));
    }

    private DuckWalk Run(Facing facing, double distance)
    {
        return Cover(facing, distance, ClipNames.StartRun, ClipNames.RunLoop, ClipNames.StopRun);
    }

    private DuckWalk Cover(Facing facing, double distance, string start, string loop, string stop)
    {
        double ends = clips.DistanceOf(start) + clips.DistanceOf(stop);
        double cycle = clips.DistanceOf(loop);
        int loops = LoopsFor(distance, ends, cycle);
        return new DuckWalk(facing, [start, .. Enumerable.Repeat(loop, loops), stop], distance / (ends + (loops * cycle)));
    }

    private static int LoopsFor(double distance, double ends, double cycle)
    {
        int fewer = Math.Max(0, (int)Math.Floor((distance - ends) / cycle));
        double shorter = ends + (fewer * cycle);
        return distance / shorter > (shorter + cycle) / distance ? fewer + 1 : fewer;
    }
}
