namespace Core.Pet;

public class BodyShape(int size, bool[] solid)
{
    public bool CatchesMouse(Coordinates cursor, Coordinates windowPosition, DogWindowDimensions window, Facing facing, bool isDragged)
    {
        if (isDragged)
        {
            return true;
        }

        int x = cursor.X - windowPosition.X;
        int y = cursor.Y - windowPosition.Y;
        if (x < 0 || y < 0 || x >= window.Width || y >= window.Height)
        {
            return false;
        }

        int row = y * size / window.Height;
        int column = x * size / window.Width;
        if (facing == Facing.Right)
        {
            column = size - 1 - column;
        }

        return solid[(row * size) + column];
    }
}
