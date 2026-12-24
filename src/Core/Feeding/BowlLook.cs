using Core.Animation;
using Core.Pet;

namespace Core.Feeding;

public record BowlLook(double X, double Y, int FoodState)
{
    public double LeftInFrame(Facing facing) => facing.InFrame(X, SpriteFacts.BowlWidth);
}
