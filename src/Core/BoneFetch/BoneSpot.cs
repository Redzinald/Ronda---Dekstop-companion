using Core.Animation;
using Core.Pet;
using Core.Presents;
using Core.Settings;

namespace Core.BoneFetch;

public class BoneSpot(ClipPlayer player, ClipCatalog clips, Turning turning, RondaSettings settings)
{
    public bool HoldsPresent { get; set; }

    public ParcelLook? Parcel => HoldsPresent && clips.BallPointOf(player.CurrentClip, player.CurrentFrame) is { } mouth
        ? new ParcelLook(
            Math.Round(mouth.X - (SpriteFacts.ParcelSize / 2.0)),
            Math.Round(mouth.Y + SpriteFacts.ParcelBelowMouth - (SpriteFacts.ParcelSize / 2.0)))
        : null;

    public Coordinates? BoneAt(Coordinates dog, DogWindowDimensions window)
    {
        return At(HoldsPresent ? Parcel?.Center : clips.BonePointOf(player.CurrentClip, player.CurrentFrame), dog, window);
    }

    public Coordinates? MouthAt(Coordinates dog, DogWindowDimensions window)
    {
        return At(clips.BonePointOf(ClipNames.BoneHoldLoop, 0), dog, window);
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

    public bool IsOnParcel(Coordinates cursor, Coordinates dog, DogWindowDimensions window)
    {
        if (Parcel is not { } parcel || At(parcel.Center, dog, window) is not { } center)
        {
            return false;
        }

        (int x, int y) = cursor - center;
        return Math.Max(Math.Abs(x), Math.Abs(y)) <= window.ToScreen(SpriteFacts.ParcelSize / 2.0);
    }

    private Coordinates? At(SpritePoint? point, Coordinates dog, DogWindowDimensions window)
    {
        if (point is null)
        {
            return null;
        }

        double x = turning.Facing.InFrame(point.X);
        return new Coordinates(dog.X + window.ToScreen(x), dog.Y + window.ToScreen(point.Y));
    }
}
