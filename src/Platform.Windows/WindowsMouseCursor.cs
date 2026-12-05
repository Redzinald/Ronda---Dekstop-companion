using Core.Abstractions;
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
}
