namespace Core.Clothes;

public record ClothesRow(int PlaceWidth, int Gap, int Count)
{
    public const int FullWidth = 388;
    public const int PagedWidth = 344;

    private int Step => PlaceWidth + Gap;

    private int ContentWidth => Math.Max(0, (Count * Step) - Gap);

    public bool IsPaged => ContentWidth > FullWidth;

    public int ViewWidth => IsPaged ? PagedWidth : FullWidth;

    public int MaxShift => IsPaged ? ContentWidth - PagedWidth : 0;

    public int PageStep => (PagedWidth + Gap) / Step * Step;

    public static ClothesRow For(ClothesPart part, int count) => part switch
    {
        ClothesPart.Head => new ClothesRow(90, 9, count),
        ClothesPart.Neck => new ClothesRow(72, 7, count),
        ClothesPart.Body => new ClothesRow(112, 4, count),
        _ => new ClothesRow(112, 8, count),
    };

    public static ClothesRow ForShop(ClothesPart shelf, int count) => shelf switch
    {
        ClothesPart.Head => new ClothesRow(80, 8, count),
        _ => For(shelf, count),
    };

    public static ClothesRow ForCostumes(int count)
    {
        return new ClothesRow(112, 4, count);
    }

    public int LeftOf(int index)
    {
        int start = IsPaged ? 0 : (FullWidth - ContentWidth) / 2;
        return start + (index * Step);
    }

    public bool IsInView(int index, int shift)
    {
        int left = LeftOf(index) - shift;
        return left >= 0 && left + PlaceWidth <= ViewWidth;
    }
}
