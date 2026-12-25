using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Core.WindowGrab;

public class WindowGrabPlanner(ClipCatalog clips, RondaSettings settings, Random random)
{
    private static readonly string[] BiteClips = [ClipNames.WindowBite, ClipNames.WindowRearLow, ClipNames.WindowRear, ClipNames.WindowJump];

    public WindowGrabPlan? Plan(Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions size, IReadOnlyList<AppWindow> frontToBack)
    {
        bool walksOff = random.NextDouble() < settings.WindowWalkOffChance;
        return Nearest(walksOff, dog, home, size, frontToBack) ?? Nearest(!walksOff, dog, home, size, frontToBack);
    }

    private WindowGrabPlan? Nearest(bool walksOff, Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions size, IReadOnlyList<AppWindow> frontToBack)
    {
        int loops = walksOff
            ? random.Next(settings.WindowWalkLoopsMin, settings.WindowWalkLoopsMax + 1)
            : random.Next(settings.WindowBackLoopsMin, settings.WindowBackLoopsMax + 1);
        List<WindowGrabPlan> plans = [];
        for (int index = 0; index < frontToBack.Count; index++)
        {
            AppWindow window = frontToBack[index];
            if (!MayBeMoved(window, home, size))
            {
                continue;
            }

            foreach (Facing facing in new[] { Facing.Left, Facing.Right })
            {
                if (PlanFor(window, facing, walksOff, loops, dog, home, size, frontToBack.Take(index)) is { } plan)
                {
                    plans.Add(plan);
                }
            }
        }

        return plans.MinBy(plan => Math.Abs(plan.SpotX - dog.X));
    }

    private bool MayBeMoved(AppWindow window, SpaceWithoutTaskbar home, DogWindowDimensions size)
    {
        int smallest = size.ToScreen(settings.WindowSmallestSide);
        return window is { IsForeground: false, IsMaximized: false, IsTopmost: false, IsAdmin: false }
            && window.IsWithin(home)
            && window.Width >= smallest
            && window.Height >= smallest;
    }

    private WindowGrabPlan? PlanFor(AppWindow window, Facing facing, bool walksOff, int wantedLoops, Coordinates dog, SpaceWithoutTaskbar home, DogWindowDimensions size, IEnumerable<AppWindow> inFront)
    {
        double bottomRow = (window.Bottom - dog.Y) / size.Scale;
        bool isLow = bottomRow > SpriteFacts.WindowBottomLowestRow;
        if (bottomRow < SpriteFacts.WindowBottomHighestRow || (isLow && walksOff))
        {
            return null;
        }

        string clip = isLow ? ClipNames.WindowBite : BiteClips.MinBy(each => Math.Abs(CatchRowOf(each) - bottomRow))!;
        WindowBite bite = new(facing, walksOff, isLow);
        int edge = bite.EdgeOf(window);
        int teethX = edge - size.ToScreen(bite.EdgePastTeeth);
        int teethY = isLow ? dog.Y + size.ToScreen(CatchRowOf(clip)) : window.Bottom - 1;
        Coordinates teeth = new(teethX, teethY);
        if (!window.Contains(teeth) || inFront.Any(each => each.Contains(teeth)))
        {
            return null;
        }

        int spotX = teethX - size.ToScreen(facing.InFrame(TeethAtCatch(clip).X) + (facing.Sign() * MovedAtCatch(clip)));
        if (home.RoomToward(Facing.Left, spotX, size) < 0 || home.RoomToward(Facing.Right, spotX, size) < 0)
        {
            return null;
        }

        int loops = Math.Min(wantedLoops, LoopsThatFit(facing, walksOff, spotX, home, size));
        if (loops < (walksOff ? settings.WindowWalkLoopsMin : settings.WindowBackLoopsMin))
        {
            return null;
        }

        Facing walkFacing = spotX < dog.X ? Facing.Left : Facing.Right;
        (IReadOnlyList<string> walk, double stretch) = WalkOf(Math.Abs(spotX - dog.X) / size.Scale);
        return new WindowGrabPlan(window, bite, clip, spotX, loops, walkFacing, walk, stretch);
    }

    private int LoopsThatFit(Facing facing, bool walksOff, int spotX, SpaceWithoutTaskbar home, DogWindowDimensions size)
    {
        (string start, string loop, string stop) = walksOff
            ? (ClipNames.WindowWalkStart, ClipNames.WindowWalkLoop, ClipNames.WindowWalkStop)
            : (ClipNames.WindowBackStart, ClipNames.WindowBackLoop, ClipNames.WindowBackStop);
        double room = home.RoomToward(walksOff ? facing : facing.Opposite(), spotX, size) / size.Scale;
        double roomForLoops = room - Math.Abs(clips.DistanceOf(start)) - Math.Abs(clips.DistanceOf(stop));
        return (int)Math.Floor(roomForLoops / Math.Abs(clips.DistanceOf(loop)));
    }

    private (IReadOnlyList<string> Clips, double Stretch) WalkOf(double distance)
    {
        double shortest = clips.DistanceOf(ClipNames.StartWalk) + clips.DistanceOf(ClipNames.StopWalk);
        if (distance < shortest * settings.WindowWalkStretchMin)
        {
            return ([], 1);
        }

        double cycle = clips.DistanceOf(ClipNames.WalkLoop);
        int cycles = Math.Max(0, (int)Math.Round((distance - shortest) / cycle));
        double stretch = Math.Clamp(distance / (shortest + (cycles * cycle)), settings.WindowWalkStretchMin, settings.WindowWalkStretchMax);
        return ([ClipNames.StartWalk, .. Enumerable.Repeat(ClipNames.WalkLoop, cycles), ClipNames.StopWalk], stretch);
    }

    private SpritePoint TeethAtCatch(string clip)
    {
        return clips.TeethPointOf(clip, clips.CatchFrameOf(clip)!.Value)!;
    }

    private double CatchRowOf(string clip)
    {
        return TeethAtCatch(clip).Y - Enumerable.Range(0, clips.CatchFrameOf(clip)!.Value).Sum(frame => clips.RiseOf(clip, frame));
    }

    private double MovedAtCatch(string clip)
    {
        return Enumerable.Range(0, clips.CatchFrameOf(clip)!.Value).Sum(frame => clips.MoveOf(clip, frame));
    }
}
