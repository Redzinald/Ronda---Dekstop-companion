using Core.Animation;
using Core.Pet;

namespace Core.Presents;

public record ParcelLook(double X, double Y)
{
    public SpritePoint Center => new(X + (SpriteFacts.ParcelSize / 2.0), Y + (SpriteFacts.ParcelSize / 2.0));

    public double LeftInFrame(Facing facing) => facing.InFrame(X, SpriteFacts.ParcelSize);
}
