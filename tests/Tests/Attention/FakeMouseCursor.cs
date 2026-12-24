using Core.Interfaces;
using Core.Pet;

namespace Tests.Attention;

public class FakeMouseCursor(int x) : IMouseCursor
{
    public int X { get; set; } = x;

    public Coordinates? GetPosition()
    {
        return new Coordinates(X, 300);
    }
}
