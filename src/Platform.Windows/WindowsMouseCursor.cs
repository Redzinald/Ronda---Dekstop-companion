using Core.Interfaces;
using Core.Pet;

namespace Platform.Windows;

public class WindowsMouseCursor : IMouseCursor
{
    public Coordinates? GetPosition()
    {
        if (OperatingSystem.IsWindows() && NativeMethods.GetCursorPos(out NativePoint point))
        {
            return new Coordinates(point.X, point.Y);
        }

        return null;
    }

    public void MoveBy(Coordinates distance)
    {
        if (OperatingSystem.IsWindows() && GetPosition() is { } position)
        {
            (int x, int y) = position + distance;
            _ = NativeMethods.SetCursorPos(x, y);
        }
    }
}
