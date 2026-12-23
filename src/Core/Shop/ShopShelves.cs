using Core.Clothes;

namespace Core.Shop;

public static class ShopShelves
{
    public static IReadOnlyList<ClothesPart> All { get; } = [ClothesPart.Head, ClothesPart.Neck, ClothesPart.Body, ClothesPart.Paws];

    public static ClothesPart Of(ClothesPart part)
    {
        return part == ClothesPart.Face ? ClothesPart.Head : part;
    }

    public static IReadOnlyList<ClothesInfo> PiecesOn(ClothesPart shelf)
    {
        return ClothesCatalog.Pieces.Where(info => Of(info.Part) == shelf).ToList();
    }
}
