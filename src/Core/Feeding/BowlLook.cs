using Core.Animation;
using Core.Pet;

namespace Core.Feeding;

public record BowlLook(double X, double Y, int FoodState)
{
    public double LeftInFrame(Facing facing) => facing == Facing.Left ? X : SpriteFacts.FrameSize - X - SpriteFacts.BowlWidth;
}
