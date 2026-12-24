using Core.Animation;
using Core.Pet;

namespace Core.Feeding;

public record BowlLook(double X, double Y, int FoodState, int? EmptyPicture = null)
{
    public int Width => EmptyPicture is null ? SpriteFacts.BowlWidth : SpriteFacts.EmptyBowlWidth;

    public int Height => EmptyPicture is null ? SpriteFacts.BowlHeight : SpriteFacts.EmptyBowlHeight;

    public double LeftInFrame(Facing facing) => facing.InFrame(X, Width);
}
