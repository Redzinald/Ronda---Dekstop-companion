using Avalonia.Media;

using Core.Shop;

namespace App.ViewModels.Shop;

public record StallPieceViewModel(StallSpot Spot, IImage Picture)
{
    public double Left => Spot switch
    {
        StallSpot.Left => 14,
        StallSpot.Middle => 58,
        _ => 104,
    };
}
