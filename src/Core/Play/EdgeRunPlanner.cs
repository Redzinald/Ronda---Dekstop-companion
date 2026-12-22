using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;
using Core.Wander;

namespace Core.Play;

public class EdgeRunPlanner(ClipCatalog clips, RondaSettings settings)
{
    private const double Exactly = 0.01;

    public EdgeRun? Plan(Coordinates dog, Facing facing, bool running, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, DogWindowDimensions window)
    {
        if (MonitorBeyond.Edge(workArea, facing, workAreas) is not { } onto)
        {
            return null;
        }

        double room = JumpTakeOff.RoomToEdge(dog.X, facing, workArea, window);
        double start = running ? 0 : clips.DistanceOf(ClipNames.StartRun);
        double stride = clips.DistanceOf(ClipNames.RunLoop);
        double stop = clips.DistanceOf(ClipNames.StopRun);
        Run? best = null;
        for (int loops = running ? 1 : 0; stop + ((start + (stride * loops)) * settings.RunStretchMin) <= room; loops++)
        {
            double stretched = start + (stride * loops);
            double longest = loops == 0 ? settings.PounceStretchMax : settings.RunStretchMax;
            double stretch = Math.Clamp((room - stop) / stretched, settings.RunStretchMin, longest);
            Run run = new(loops, stretch, room - stop - (stretched * stretch));
            if (best is null || IsBetter(run, best))
            {
                best = run;
            }
        }

        best ??= running ? new Run(1, Math.Clamp((room - stop) / stride, 0, settings.RunStretchMin), 0) : null;
        List<string> clipsToPlay = [];
        if (best is not null)
        {
            if (!running)
            {
                clipsToPlay.Add(ClipNames.StartRun);
            }

            clipsToPlay.AddRange(Enumerable.Repeat(ClipNames.RunLoop, running ? best.Loops - 1 : best.Loops));
            clipsToPlay.Add(ClipNames.StopRun);
        }

        clipsToPlay.Add(ClipNames.JumpForward);
        int frames = clipsToPlay.Sum(clips.FramesOf) + (running ? clips.FramesOf(ClipNames.RunLoop) : 0);
        return new EdgeRun(facing, clipsToPlay, best?.Stretch ?? 1, onto, frames);
    }

    private static bool IsBetter(Run run, Run best)
    {
        if (Math.Abs(run.Left - best.Left) > Exactly)
        {
            return run.Left < best.Left;
        }

        return Math.Abs(run.Stretch - 1) < Math.Abs(best.Stretch - 1);
    }

    private sealed record Run(int Loops, double Stretch, double Left);
}
