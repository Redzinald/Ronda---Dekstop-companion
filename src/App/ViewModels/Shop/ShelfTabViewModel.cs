using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;

using Core.Clothes;
using Core.Shop;

namespace App.ViewModels.Shop;

public partial class ShelfTabViewModel(ClothesPart? shelf, ShopStall stall, int index) : ObservableObject
{
    private const double ShelfWidth = 62;
    private const double CostumesWidth = 80;
    private const double Gap = 4;

    public string Name { get; } = shelf?.ToText() ?? "Costumes";

    public double Width { get; } = shelf is null ? CostumesWidth : ShelfWidth;

    public double PictureLeft { get; } = -index * (ShelfWidth + Gap);

    public bool IsSelected => stall.Shelf == shelf;

    public void Refresh()
    {
        OnPropertyChanged(nameof(IsSelected));
    }

    [RelayCommand]
    private void Show()
    {
        if (shelf is { } part)
        {
            stall.Show(part);
        }
        else
        {
            stall.ShowCostumes();
        }
    }
}
