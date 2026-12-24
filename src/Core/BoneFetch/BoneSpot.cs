using Core.Animation;
using Core.Pet;
using Core.Settings;

namespace Core.BoneFetch;

public class BoneSpot(ClipPlayer player, ClipCatalog clips, Turning turning, RondaSettings settings)
{
    public Coordinates? BoneAt(Coordinates dog, DogWindowDimensions window)
    {
        return At(player.CurrentClip, player.CurrentFrame, dog, window);
    }

    public Coordinates? MouthAt(Coordinates dog, DogWindowDimensions window)
    {
        return At(ClipNames.BoneHoldLoop, 0, dog, window);
    }

    public bool IsOnBone(Coordinates cursor, Coordinates dog, DogWindowDimensions window)
    {
        if (BoneAt(dog, window) is not { } bone)
        {
            return false;
        }

        (int x, int y) = cursor - bone;
        return Math.Sqrt(((double)x * x) + ((double)y * y)) <= settings.BoneClickReach * window.Scale;
    }

    private Coordinates? At(string clip, int frame, Coordinates dog, DogWindowDimensions window)
    {
        if (clips.BonePointOf(clip, frame) is not { } point)
        {
            return null;
        }

        double x = turning.Facing == Facing.Left ? point.X : SpriteFacts.FrameSize - point.X;
        return new Coordinates(dog.X + window.ToScreen(x), dog.Y + window.ToScreen(point.Y));
    }
}
