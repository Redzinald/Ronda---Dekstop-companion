using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Core.Tricks;

public class KissRunPlanner(ClipCatalog clips, RondaSettings settings)
{
    public KissRun? PlanToTheMiddle(Coordinates dog, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        double start = clips.DistanceOf(ClipNames.StartRun);
        double stride = clips.DistanceOf(ClipNames.RunLoop);
        double toTheRight = (workArea.X + (workArea.Width / 2) - window.CenterOf(dog).X) / window.Scale;
        double running = Math.Abs(toTheRight) - clips.DistanceOf(ClipNames.StopRun);
        if (running < (start + stride) * settings.RunStretchMin)
        {
            return null;
        }

        int loops = Math.Max(1, (int)Math.Round((running - start) / stride));
        double stretch = Math.Clamp(running / (start + (stride * loops)), settings.RunStretchMin, settings.RunStretchMax);
        return new KissRun(
            toTheRight < 0 ? Facing.Left : Facing.Right,
            [ClipNames.StartRun, .. Enumerable.Repeat(ClipNames.RunLoop, loops), ClipNames.StopRun],
            stretch);
    }
}
