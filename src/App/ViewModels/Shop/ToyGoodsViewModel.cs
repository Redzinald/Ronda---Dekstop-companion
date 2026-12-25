using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;

using Core.Play;
using Core.Shop;

namespace App.ViewModels.Shop;

public partial class ToyGoodsViewModel(Toy toy, ToyStall stall, ToyPictures pictures) : ObservableObject
{
    public IImage? Picture => pictures.OnTile(toy);

    public int Price => stall.PriceOf(toy);

    public bool IsPicked => stall.Picked == toy;

    public string ScreenReaderName => $"{toy.ToText()}, {Price.ToBonesText()}{(IsPicked ? ", picked" : string.Empty)}";

    [RelayCommand]
    private void Pick()
    {
        stall.Pick(toy);
    }
}
