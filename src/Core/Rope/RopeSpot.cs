using Core.Animation;
using Core.Pet;
using Core.Settings;

namespace Core.Rope;

public class RopeSpot(ClipPlayer player, ClipCatalog clips, Turning turning, RondaSettings settings)
{
    public bool CanBeTaken { get; set; }

    public IReadOnlyList<Coordinates> Lying { get; set; } = [];

    public bool IsInTheStrip => player.CurrentClip == ClipNames.TugWin || player.CurrentClip.StartsWith(ClipNames.RopeClipPrefix, StringComparison.Ordinal);

    public Coordinates? MouthAt(Coordinates dog, DogWindowDimensions window)
    {
        return clips.RopePointOf(player.CurrentClip, player.CurrentFrame) is { } mouth
            ? new Coordinates(dog.X + window.ToScreen(turning.Facing.InFrame(mouth.X)), dog.Y + window.ToScreen(mouth.Y))
            : null;
    }

    public bool IsOnRope(Coordinates cursor, Coordinates dog, DogWindowDimensions window)
    {
        return IsOnLyingRope(cursor, window) || (CanBeTaken && MouthAt(dog, window) is { } mouth && IsNear(cursor, mouth, window));
    }

    public bool IsOnLyingRope(Coordinates cursor, DogWindowDimensions window)
    {
        return Lying.Any(point => IsNear(cursor, point, window));
    }

    private bool IsNear(Coordinates cursor, Coordinates point, DogWindowDimensions window)
    {
        (int x, int y) = cursor - point;
        return double.Hypot(x, y) <= settings.RopeClickReach * window.Scale;
    }
}
