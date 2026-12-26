using Core.Animation;
using Core.Pet;
using Core.Settings;

namespace Core.Duck;

public class DuckSpot(ClipPlayer player, ClipCatalog clips, Turning turning, RondaSettings settings)
{
    public bool CanBePressed { get; set; }

    public Coordinates? DuckAt(Coordinates dog, DogWindowDimensions window)
    {
        return clips.DuckPointOf(player.CurrentClip, player.CurrentFrame) is { } duck
            ? new Coordinates(dog.X + window.ToScreen(turning.Facing.InFrame(duck.X)), dog.Y + window.ToScreen(duck.Y))
            : null;
    }

    public bool IsOnDuck(Coordinates cursor, Coordinates dog, DogWindowDimensions window)
    {
        if (!CanBePressed || DuckAt(dog, window) is not { } duck)
        {
            return false;
        }

        (int x, int y) = cursor - duck;
        return double.Hypot(x, y) <= settings.DuckClickReach * window.Scale;
    }
}
