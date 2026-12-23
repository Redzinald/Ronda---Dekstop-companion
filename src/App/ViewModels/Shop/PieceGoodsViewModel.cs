using Avalonia.Media;

using App.Extensions;
using App.Services;

using Core.Clothes;
using Core.Shop;

namespace App.ViewModels.Shop;

public class PieceGoodsViewModel(ClothesInfo info, ShopStall stall, Wardrobe wardrobe, ClothesPictures pictures, int index)
    : GoodsViewModel(stall.Pager, index)
{
    public override IImage Picture => pictures.Of(new ClothesItem(info.Piece, wardrobe.ColourOf(info.Piece)));

    public override int Price => stall.PriceOf(info);

    public override bool IsYours => wardrobe.Owns(info.Piece);

    public override bool IsPicked => stall.Picked == info;

    protected override string Name => info.Piece.ToFullText();

    protected override void Pick()
    {
        stall.Pick(info.Piece);
    }
}
