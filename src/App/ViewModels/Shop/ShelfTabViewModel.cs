using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;

using Core.Clothes;
using Core.Shop;

namespace App.ViewModels.Shop;

public partial class ShelfTabViewModel(ClothesPart? shelf, ShopStall stall) : ObservableObject
{
    public string Name { get; } = shelf?.ToText() ?? "Costumes";

    public double Width { get; } = shelf switch
    {
        null => 105,
        ClothesPart.Body => 70,
        _ => 71,
    };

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
