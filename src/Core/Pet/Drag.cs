using Core.Animation;
using Core.Ground;
using Core.Settings;

namespace Core.Pet;

public class Drag(Turning turning, TimeProvider time, RondaSettings settings)
{
    private Coordinates _grabOffset = new(0, 0);
    private long _grabbedAt;

    public bool IsActive { get; set; }

    public void Grab(Coordinates cursor, Coordinates windowPosition, SpritePoint anchor, DogWindowDimensions window)
    {
        IsActive = true;
        turning.StartFrom(cursor.X);
        Coordinates scruff = ScruffInWindow(anchor, window);
        _grabOffset = new Coordinates(windowPosition.X + scruff.X - cursor.X, windowPosition.Y + scruff.Y - cursor.Y);
        _grabbedAt = time.GetTimestamp();
    }

    public Coordinates Follow(Coordinates cursor, SpaceWithoutTaskbar workArea, DogWindowDimensions window, SpritePoint anchor, int bottomRow)
    {
        turning.Follow(cursor.X, window);

        Coordinates scruff = ScruffInWindow(anchor, window);
        double fade = Math.Exp(-time.GetElapsedTime(_grabbedAt).TotalSeconds / settings.GrabOffsetFade.TotalSeconds);
        Coordinates wanted = new(
            cursor.X - scruff.X + (int)Math.Round(_grabOffset.X * fade),
            cursor.Y - scruff.Y + (int)Math.Round(_grabOffset.Y * fade));
        return GroundPlacement.KeepAboveGround(wanted, workArea, window, bottomRow);
    }

    public void Release()
    {
        IsActive = false;
    }

    private Coordinates ScruffInWindow(SpritePoint anchor, DogWindowDimensions window)
    {
        double column = turning.Facing == Facing.Left ? anchor.X : SpriteFacts.FrameSize - 1 - anchor.X;
        return new Coordinates((int)Math.Round(column * window.Scale), (int)Math.Round(anchor.Y * window.Scale));
    }
}
