namespace Core.Clothes;

public record ClothesRow(int PlaceWidth, int Gap, int Count)
{
    public const int FullWidth = 388;
    public const int PagedWidth = 344;
    public const int PageStep = 348;

    private int ContentWidth => Math.Max(0, (Count * (PlaceWidth + Gap)) - Gap);

    public bool IsPaged => ContentWidth > FullWidth;

    public int ViewWidth => IsPaged ? PagedWidth : FullWidth;

    public int MaxShift => IsPaged ? ContentWidth - PagedWidth : 0;

    public static ClothesRow For(ClothesPart part, int count) => part switch
    {
        ClothesPart.Head => new ClothesRow(90, 9, count),
        ClothesPart.Neck => new ClothesRow(72, 7, count),
        ClothesPart.Body => new ClothesRow(112, 4, count),
        _ => new ClothesRow(112, 8, count),
    };

    public static ClothesRow ForCostumes(int count)
    {
        return new ClothesRow(112, 4, count);
    }

    public int LeftOf(int index)
    {
        int start = IsPaged ? 0 : (FullWidth - ContentWidth) / 2;
        return start + (index * (PlaceWidth + Gap));
    }

    public bool IsInView(int index, int shift)
    {
        int left = LeftOf(index) - shift;
        return left >= 0 && left + PlaceWidth <= ViewWidth;
    }
}
