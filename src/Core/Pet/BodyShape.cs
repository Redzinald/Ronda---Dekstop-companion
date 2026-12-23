namespace Core.Pet;

public class BodyShape(int size, bool[] solid)
{
    public bool CatchesMouse(Coordinates cursor, Coordinates windowPosition, DogWindowDimensions window, Facing facing, bool isPressed)
    {
        if (isPressed)
        {
            return true;
        }

        (int column, int row) = FramePixel.Under(cursor, windowPosition, window, facing, size);
        return column >= 0 && row >= 0 && column < size && row < size && solid[(row * size) + column];
    }
}
