using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Core.Tricks;

public class WallFlipPlanner(ClipCatalog clips, RondaSettings settings)
{
    private const double RoundingSlack = 1;

    public WallFlipPlan? Plan(int dogX, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        if (MonitorBeyond.NearestFreeSide(workArea, dogX, window, workAreas) is not { } wall)
        {
            return null;
        }

        double runUp = RunUpDistance(dogX, wall, workArea, window);
        if (LoopsFor(runUp) is { } loops)
        {
            return new WallFlipPlan(wall, 0, 1, loops);
        }

        double behind = workArea.RoomToward(wall.Opposite(), dogX, window) / window.Scale;
        return RunAwayFirst(wall, runUp, behind) ?? RunAwayFirst(wall, runUp, double.PositiveInfinity);
    }

    public double RunUpStretch(int loops, int dogX, Facing wall, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        return RunUpDistance(dogX, wall, workArea, window) / RunDistance(loops);
    }

    private static double RunUpDistance(int dogX, Facing wall, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        return (workArea.RoomToward(wall, dogX, window) / window.Scale) - SpriteFacts.FlipStartsFromEdge;
    }

    private double RunDistance(int loops)
    {
        return clips.DistanceOf(ClipNames.StartRun) + (loops * clips.DistanceOf(ClipNames.RunLoop));
    }

    private int? LoopsFor(double runUp)
    {
        int? best = null;
        double bestStretch = 0;
        for (int loops = 0; RunDistance(loops) * settings.RunStretchMin <= runUp; loops++)
        {
            double stretch = runUp / RunDistance(loops);
            if (stretch <= settings.RunStretchMax && (best is null || IsCloserToNormal(stretch, bestStretch)))
            {
                best = loops;
                bestStretch = stretch;
            }
        }

        return best;
    }

    private WallFlipPlan? RunAwayFirst(Facing wall, double runUp, double mostAway)
    {
        double stop = clips.DistanceOf(ClipNames.StopRun);
        for (int loops = 1; (RunDistance(loops) * settings.RunStretchMin) + stop <= mostAway; loops++)
        {
            double run = RunDistance(loops);
            double longest = Math.Min(run * settings.RunStretchMax, mostAway - stop);
            if (AwayStretch(run, longest, runUp + stop) is { } stretch)
            {
                return new WallFlipPlan(wall, loops, stretch, LoopsFor(runUp + stop + (run * stretch))!.Value);
            }
        }

        return null;
    }

    private double? AwayStretch(double run, double longest, double runUpWithoutIt)
    {
        double shortest = run * settings.RunStretchMin;
        double? best = null;
        for (int loops = 0; RunDistance(loops) * settings.RunStretchMin <= runUpWithoutIt + longest; loops++)
        {
            double from = Math.Max(shortest, (RunDistance(loops) * settings.RunStretchMin) + RoundingSlack - runUpWithoutIt);
            double to = Math.Min(longest, (RunDistance(loops) * settings.RunStretchMax) - RoundingSlack - runUpWithoutIt);
            if (from > to)
            {
                continue;
            }

            double stretch = Math.Clamp(run, from, to) / run;
            if (best is null || IsCloserToNormal(stretch, best.Value))
            {
                best = stretch;
            }
        }

        return best;
    }

    private static bool IsCloserToNormal(double stretch, double than)
    {
        return Math.Abs(stretch - 1) < Math.Abs(than - 1);
    }
}
