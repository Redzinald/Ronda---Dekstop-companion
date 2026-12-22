using Core.Pet;

namespace Core.Ground;

public record MonitorBounds(int Left, int Top, int Right, int Bottom)
{
    public bool Contains(Coordinates point) => point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;
}
