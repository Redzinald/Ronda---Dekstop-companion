using Core.Animation;

namespace Core.Pet;

public record FramePixel(int Column, int Row)
{
    public static FramePixel Under(Coordinates cursor, Coordinates dog, DogWindowDimensions window, Facing facing, int frameSize = SpriteFacts.FrameSize)
    {
        (int x, int y) = cursor - dog;
        int column = (int)Math.Floor(x * frameSize / (double)window.Width);
        int row = (int)Math.Floor(y * frameSize / (double)window.Height);
        return new FramePixel(facing == Facing.Right ? frameSize - 1 - column : column, row);
    }
}
