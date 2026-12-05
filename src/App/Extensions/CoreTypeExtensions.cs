using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

using Core.Ground;
using Core.Pet;

namespace App.Extensions;

public static class CoreTypeExtensions
{
    public static SpaceWithoutTaskbar ToSpaceWithoutTaskbar(this Screen screen) =>
        new(screen.WorkingArea.X, screen.WorkingArea.Y, screen.WorkingArea.Width, screen.WorkingArea.Height);

    public static DogWindowDimensions DimensionsAt(this Window window, double scaling) =>
        new(PixelSize.FromSize(window.DesiredSize, scaling).Width, PixelSize.FromSize(window.DesiredSize, scaling).Height);

    public static Coordinates ToCoordinates(this PixelPoint point) => new(point.X, point.Y);

    public static PixelPoint ToPixelPoint(this Coordinates coordinates) => new(coordinates.X, coordinates.Y);
}
