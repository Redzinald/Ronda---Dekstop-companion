using Avalonia;
using Avalonia.Platform;

using Core.Ground;
using Core.Pet;

namespace App.Extensions;

public static class CoreTypeExtensions
{
    public static SpaceWithoutTaskbar ToSpaceWithoutTaskbar(this Screen screen) =>
        new(screen.WorkingArea.X, screen.WorkingArea.Y, screen.WorkingArea.Width, screen.WorkingArea.Height);

    public static MonitorBounds ToMonitorBounds(this Screen screen) =>
        new(screen.Bounds.X, screen.Bounds.Y, screen.Bounds.Right, screen.Bounds.Bottom);

    public static Coordinates ToCoordinates(this PixelPoint point) => new(point.X, point.Y);

    public static PixelPoint ToPixelPoint(this Coordinates coordinates) => new(coordinates.X, coordinates.Y);
}
