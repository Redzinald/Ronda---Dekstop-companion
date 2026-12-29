using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Core.Tricks;

public class Stumble(ClipPlayer player, ClipCatalog clips, Turning turning)
{
    private readonly Stride _stride = new(clips);

    public Coordinates Step(Coordinates dog, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (player.CurrentClip != ClipNames.FailHighFive)
        {
            return dog;
        }

        if (player.CurrentFrame == 0)
        {
            _stride.Begin(dog.X, turning.Facing);
        }

        _stride.Step(player.CurrentClip, player.CurrentFrame);
        return dog with { X = workArea.KeepInside(_stride.XAfter(_stride.Moved, window), window) };
    }
}
