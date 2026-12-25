using Core.Interfaces;
using Core.Pet;

namespace Tests.Attention;

public class FakeMouseCursor(int x) : IMouseCursor
{
    public int X { get; set; } = x;

    public int Y { get; set; } = 300;

    public Coordinates? GetPosition()
    {
        return new Coordinates(X, Y);
    }

    public void MoveBy(Coordinates distance)
    {
        X += distance.X;
        Y += distance.Y;
    }
}
