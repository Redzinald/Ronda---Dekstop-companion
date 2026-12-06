namespace Core.Pet;

public record Coordinates(int X, int Y)
{
    public static Coordinates operator +(Coordinates left, Coordinates right) => new(left.X + right.X, left.Y + right.Y);

    public static Coordinates operator -(Coordinates left, Coordinates right) => new(left.X - right.X, left.Y - right.Y);

    public static Coordinates operator *(Coordinates coordinates, double factor) => new((int)Math.Round(coordinates.X * factor), (int)Math.Round(coordinates.Y * factor));
}
