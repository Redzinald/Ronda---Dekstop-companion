using Avalonia.Media;

using App.Extensions;
using App.Services;

using Core.Clothes;
using Core.Shop;

namespace App.ViewModels.Shop;

public class CostumeGoodsViewModel(Costume costume, ShopStall stall, Wardrobe wardrobe, ClothesPictures pictures, int index)
    : GoodsViewModel(stall.Pager, index)
{
    public override IImage Picture => pictures.Of(costume.Name);

    public override int Price => stall.PriceOf(costume);

    public override bool IsYours => wardrobe.Owns(costume);

    public override bool IsPicked => stall.PickedCostume == costume;

    protected override string Name => costume.Name.ToText();

    protected override void Pick()
    {
        stall.Pick(costume);
    }
}
