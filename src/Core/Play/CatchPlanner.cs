using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Core.Play;

public class CatchPlanner(ClipCatalog clips, RondaSettings settings)
{
    private const double Exactly = 0.01;
    private static readonly string[] Catches = [ClipNames.CatchHigh, ClipNames.CatchMid, ClipNames.CatchLow];

    public TimeSpan FrameDuration => clips.FrameDurationOf(ClipNames.RunLoop);

    public CatchPlan? Plan(IReadOnlyList<BallPoint> path, Coordinates dog, DogWindowDimensions window, SpaceWithoutTaskbar workArea, Facing? running = null, int mostStrides = int.MaxValue, bool snap = false)
    {
        return Search(path, dog, window, workArea, running, mostStrides, Exactly)
            ?? (snap ? Search(path, dog, window, workArea, running, mostStrides, settings.CatchReach * window.Scale) : null);
    }

    public CatchAim? AimFor(string clip, Coordinates dog, Facing facing, double stride, DogWindowDimensions window, SpaceWithoutTaskbar workArea)
    {
        if (clips.CatchFrameOf(clip) is not { } catchFrame)
        {
            return null;
        }

        int loops = settings.AimedThrowLoops;
        double strides = loops * clips.DistanceOf(ClipNames.RunLoop);
        double start = clips.DistanceOf(ClipNames.StartRun);
        if (!EndsInside(dog, facing, start + (stride * (strides + clips.DistanceOf(clip))), window, workArea))
        {
            return null;
        }

        int sign = facing == Facing.Left ? -1 : 1;
        Coordinates there = dog with { X = dog.X + (sign * window.ToScreen(start + (stride * (strides + MovedBefore(clip, catchFrame))))) };
        int frame = clips.FramesOf(ClipNames.StartRun) + (loops * clips.FramesOf(ClipNames.RunLoop)) + catchFrame;
        return MouthAt(clip, catchFrame, there, facing, window) is { } target ? new CatchAim(target, FrameDuration * frame) : null;
    }

    public BallPoint? MouthAt(string clip, int frame, Coordinates dog, Facing facing, DogWindowDimensions window)
    {
        return clips.BallPointOf(clip, frame) is { } point
            ? new BallPoint(dog.X + (window.Scale * InFrame(point.X, facing)), dog.Y + (window.Scale * point.Y))
            : null;
    }

    public bool IsAhead(BallPoint ball, Coordinates dog, Facing facing, DogWindowDimensions window)
    {
        BallPoint? mouth = MouthAt(ClipNames.CatchLow, clips.CatchFrameOf(ClipNames.CatchLow) ?? 0, dog, facing, window);
        return mouth is not null && (ball.X - mouth.X) * (facing == Facing.Left ? -1 : 1) > 0;
    }

    public static bool EndsInside(Coordinates dog, Facing facing, double distance, DogWindowDimensions window, SpaceWithoutTaskbar workArea)
    {
        int end = dog.X + ((facing == Facing.Left ? -1 : 1) * window.ToScreen(distance));
        return end >= workArea.X && end + window.Width <= workArea.Right;
    }

    private static double InFrame(double x, Facing facing)
    {
        return facing == Facing.Left ? x : SpriteFacts.FrameSize - x;
    }

    private static bool IsBetter(int frame, double stretch, CatchPlan? best)
    {
        return best is null || frame < best.Frame || (frame == best.Frame && Math.Abs(stretch - 1) < Math.Abs(best.Stretch - 1));
    }

    private CatchPlan? Search(IReadOnlyList<BallPoint> path, Coordinates dog, DogWindowDimensions window, SpaceWithoutTaskbar workArea, Facing? running, int mostStrides, double slack)
    {
        bool fromStandstill = running is null;
        int leadIn = fromStandstill ? clips.FramesOf(ClipNames.StartRun) : 0;
        double leadInDistance = fromStandstill ? clips.DistanceOf(ClipNames.StartRun) : 0;
        Facing[] facings = running is { } facing ? [facing] : [Facing.Left, Facing.Right];
        CatchPlan? best = null;
        foreach (string clip in Catches)
        {
            int catchFrame = clips.CatchFrameOf(clip) ?? 0;
            double longestBefore = 0;
            for (int loops = fromStandstill ? 0 : 1; loops <= mostStrides; loops++)
            {
                int frame = leadIn + (loops * clips.FramesOf(ClipNames.RunLoop)) + catchFrame;
                if (frame >= path.Count || (best is not null && frame > best.Frame))
                {
                    break;
                }

                double strides = leadInDistance + (loops * clips.DistanceOf(ClipNames.RunLoop));
                double toCatch = strides + MovedBefore(clip, catchFrame);
                double longest = loops == 0 ? settings.PounceStretchMax : settings.RunStretchMax;
                double shortest = loops == 0 ? 0 : fromStandstill ? Math.Min(settings.RunStretchMin, longestBefore / toCatch) : settings.RunStretchMin;
                longestBefore = longest * toCatch;
                Chase chase = new(toCatch, strides + clips.DistanceOf(clip), shortest, longest);
                foreach (Facing each in facings)
                {
                    if (StretchToReach(clip, catchFrame, path[frame], chase, dog, each, window, workArea, slack) is { } stretch && IsBetter(frame, stretch, best))
                    {
                        best = new CatchPlan(clip, each, loops, stretch, frame);
                    }
                }
            }
        }

        return best;
    }

    private double? StretchToReach(string clip, int catchFrame, BallPoint ball, Chase chase, Coordinates dog, Facing facing, DogWindowDimensions window, SpaceWithoutTaskbar workArea, double slack)
    {
        if (clips.BallPointOf(clip, catchFrame) is not { } mouth)
        {
            return null;
        }

        double scale = window.Scale;
        double below = ball.Y - (dog.Y + (scale * mouth.Y));
        double reach = settings.CatchPlanReach * scale;
        bool fitsHeight = clip == ClipNames.CatchLow ? below >= -reach : Math.Abs(below) <= reach;
        if (!fitsHeight)
        {
            return null;
        }

        int sign = facing == Facing.Left ? -1 : 1;
        double ahead = (ball.X - dog.X - (scale * InFrame(mouth.X, facing))) * sign / scale;
        double room = (facing == Facing.Left ? dog.X - workArea.X : workArea.Right - window.Width - dog.X) / scale;
        double longest = Math.Min(chase.Longest, room / chase.ToEnd);
        if (longest < chase.Shortest)
        {
            return null;
        }

        double stretch = Math.Clamp(ahead / chase.ToCatch, chase.Shortest, longest);
        double miss = Math.Abs((stretch * chase.ToCatch) - ahead) * scale;
        return miss <= slack ? stretch : null;
    }

    private double MovedBefore(string clip, int frame)
    {
        double moved = 0;
        for (int i = 0; i < frame; i++)
        {
            moved += clips.MoveOf(clip, i);
        }

        return moved;
    }

    private sealed record Chase(double ToCatch, double ToEnd, double Shortest, double Longest);
}
