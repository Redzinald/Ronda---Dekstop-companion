using Avalonia.Media;

using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;
using App.ViewModels.Clothes;

using Core.Clothes;
using Core.Shop;

namespace App.ViewModels.Shop;

public partial class GoodsViewModel(ClothesInfo info, ShopStall stall, Wardrobe wardrobe, ClothesPictures pictures, int index)
    : PlaceViewModel(stall.Pager, index)
{
    public int Price { get; } = stall.PriceOf(info);

    public IImage Picture => pictures.Of(new ClothesItem(info.Piece, wardrobe.ColourOf(info.Piece)));

    public bool IsYours => wardrobe.Owns(info.Piece);

    public bool IsPicked => stall.Picked == info;

    public string ScreenReaderName => $"{info.Piece.ToFullText()}, {(IsYours ? "yours" : Price.ToBonesText())}{(IsPicked ? ", picked" : string.Empty)}";

    [RelayCommand]
    private void Pick()
    {
        stall.Pick(info.Piece);
    }
}
