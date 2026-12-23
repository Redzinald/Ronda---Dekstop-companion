using Core.Clothes;

namespace Tests.Clothes;

public class ClothesRowTests
{
    [Theory]
    [InlineData(ClothesPart.Neck, 5, 0)]
    [InlineData(ClothesPart.Head, 1, 149)]
    [InlineData(ClothesPart.Face, 2, 78)]
    public void CentresTheRowWhenItFits(ClothesPart part, int count, int firstLeft)
    {
        ClothesRow row = ClothesRow.For(part, count);

        Assert.False(row.IsPaged);
        Assert.Equal(firstLeft, row.LeftOf(0));
        Assert.Equal(0, row.MaxShift);
    }

    [Fact]
    public void PagesARowThatDoesNotFit()
    {
        ClothesRow row = ClothesRow.For(ClothesPart.Body, 7);

        Assert.True(row.IsPaged);
        Assert.Equal(0, row.LeftOf(0));
        Assert.Equal(ClothesRow.PagedWidth, row.ViewWidth);
        Assert.Equal([true, true, true, false], Enumerable.Range(0, 4).Select(index => row.IsInView(index, 0)));
        Assert.Equal([false, false, false, true, true, true, false], Enumerable.Range(0, 7).Select(index => row.IsInView(index, row.PageStep)));
    }

    [Theory]
    [InlineData(7)]
    [InlineData(5)]
    [InlineData(4)]
    public void TheLastPageEndsWithTheLastPiece(int count)
    {
        ClothesRow row = ClothesRow.For(ClothesPart.Body, count);

        Assert.Equal([true, true, true], Enumerable.Range(count - 3, 3).Select(index => row.IsInView(index, row.MaxShift)));
    }

    [Theory]
    [InlineData(ClothesPart.Head, 6)]
    [InlineData(ClothesPart.Body, 7)]
    public void APageInTheShopHoldsOnlyWholePieces(ClothesPart shelf, int count)
    {
        ClothesRow row = ClothesRow.ForShop(shelf, count);
        int onAPage = row.PageStep / (row.PlaceWidth + row.Gap);

        Assert.True(row.IsPaged);
        Assert.Equal(ClothesRow.PagedWidth, row.LeftOf(onAPage - 1) + row.PlaceWidth);
        Assert.Equal(Enumerable.Range(count - onAPage, onAPage), Enumerable.Range(0, count).Where(index => row.IsInView(index, row.MaxShift)));
    }

    [Fact]
    public void AnEmptyRowHasNoPages()
    {
        Assert.False(ClothesRow.ForCostumes(0).IsPaged);
    }
}
