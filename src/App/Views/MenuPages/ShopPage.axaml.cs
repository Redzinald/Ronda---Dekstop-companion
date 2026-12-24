using Avalonia;
using Avalonia.Controls;

using App.Extensions;
using App.ViewModels.Shop;

using Core.Clothes;

namespace App.Views.MenuPages;

public partial class ShopPage : UserControl
{
    private const double SpriteScale = 2;

    private ShopViewModel? _shop;

    public ShopPage()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        if (_shop is not null)
        {
            _shop.Bought -= ShowCollected;
        }

        _shop = DataContext as ShopViewModel;
        if (_shop is not null)
        {
            _shop.Bought += ShowCollected;
        }
    }

    private void ShowCollected(IReadOnlyList<ClothesItem> items)
    {
        PixelPoint button = BuyButton.PointToScreen(new Rect(BuyButton.Bounds.Size).Center);
        if (TopLevel.GetTopLevel(this) is { } window && window.Screens?.ScreenFromPoint(button) is { } screen)
        {
            _shop?.ShowCollected(items, button.ToCoordinates(), screen.ToSpaceWithoutTaskbar(), SpriteScale * window.RenderScaling);
        }
    }
}
