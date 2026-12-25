using Core.Ground;
using Core.Pet;

namespace Core.WindowGrab;

public record AppWindow(nint Id, int Left, int Top, int Right, int Bottom, bool IsForeground = false, bool IsMaximized = false, bool IsTopmost = false, bool IsAdmin = false)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;

    public Coordinates TopLeft => new(Left, Top);

    public bool Contains(Coordinates point) => point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;

    public bool IsWithin(SpaceWithoutTaskbar area) => Left >= area.X && Top >= area.Y && Right <= area.Right && Bottom <= area.Bottom;
}
