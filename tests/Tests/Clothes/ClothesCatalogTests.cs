using Core.Clothes;

namespace Tests.Clothes;

public class ClothesCatalogTests
{
    [Fact]
    public void HasEveryPieceOnce()
    {
        Assert.Equal(Enum.GetValues<ClothesPiece>(), ClothesCatalog.Pieces.Select(info => info.Piece));
    }

    [Fact]
    public void HasOneLookForEachPictureInTheStrip()
    {
        Assert.Equal(72, ClothesCatalog.Pieces.Sum(info => info.Colours.Count));
    }

    [Fact]
    public void EveryCostumeUsesRealColoursAndOnePiecePerPart()
    {
        Assert.Equal(Enum.GetValues<CostumeName>(), ClothesCatalog.Costumes.Select(costume => costume.Name));
        Assert.All(ClothesCatalog.Costumes, costume =>
        {
            Assert.All(costume.Items, item => Assert.Contains(item.Colour, ClothesCatalog.Of(item.Piece).Colours));
            Assert.Distinct(costume.Items.Select(item => ClothesCatalog.Of(item.Piece).Part));
        });
    }
}
