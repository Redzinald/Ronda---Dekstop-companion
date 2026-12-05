using Core.Animation;
using Core.Ground;

namespace Core.Pet;

public class Drag(Turning turning)
{
    public bool IsActive { get; set; }

    public void Grab(Coordinates cursor)
    {
        IsActive = true;
        turning.StartFrom(cursor.X);
    }

    public Coordinates Follow(Coordinates cursor, SpaceWithoutTaskbar workArea, DogWindowDimensions windowSize)
    {
        turning.Follow(cursor.X, windowSize);

        int scruffColumn = turning.Facing == Facing.Left ? SpriteFacts.HangingScruff.X : SpriteFacts.FrameSize - 1 - SpriteFacts.HangingScruff.X;
        Coordinates wanted = new(cursor.X - windowSize.ToScreen(scruffColumn), cursor.Y - windowSize.ToScreen(SpriteFacts.HangingScruff.Y));
        return GroundPlacement.KeepAboveGround(wanted, workArea, windowSize, SpriteFacts.HangingBottomRow);
    }

    public void Release()
    {
        IsActive = false;
    }
}
