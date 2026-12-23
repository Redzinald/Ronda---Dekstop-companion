using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;

using Core.Clothes;
using Core.Shop;

namespace App.ViewModels.Shop;

public partial class ShelfTabViewModel(ClothesPart shelf, ShopStall stall) : ObservableObject
{
    public string Name { get; } = shelf.ToText();

    public bool IsSelected => stall.Shelf == shelf;

    public void Refresh()
    {
        OnPropertyChanged(nameof(IsSelected));
    }

    [RelayCommand]
    private void Show()
    {
        stall.Show(shelf);
    }
}
