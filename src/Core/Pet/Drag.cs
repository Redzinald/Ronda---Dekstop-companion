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
        _grabOffset = windowPosition + scruff - cursor;
        _grabbedAt = time.GetTimestamp();
    }

    public Coordinates Follow(Coordinates cursor, SpaceWithoutTaskbar workArea, DogWindowDimensions window, SpritePoint anchor, int bottomRow)
    {
        turning.Follow(cursor.X, window);

        Coordinates scruff = ScruffInWindow(anchor, window);
        double fade = Math.Exp(-time.GetElapsedTime(_grabbedAt).TotalSeconds / settings.GrabOffsetFade.TotalSeconds);
        Coordinates wanted = cursor - scruff + (_grabOffset * fade);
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
