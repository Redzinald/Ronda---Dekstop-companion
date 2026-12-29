using Core.Clothes;
using Core.Settings;

using Tests.Menu.Scene;
using Tests.Pet;

namespace Tests.Clothes;

public class ClothesBrowserTests
{
    private readonly ClothesBrowser _browser;

    public ClothesBrowserTests()
    {
        RondaSettings settings = new() { StartingClothes = Enum.GetValues<ClothesPiece>().ToHashSet() };
        _browser = new ClothesBrowser(new Wardrobe(new FakePetMemoryStore(), settings), new RowPager(new FakeSystemAnimations(), settings));
    }

    [Fact]
    public void StartsOnHisHead()
    {
        Assert.Equal(ClothesPart.Head, _browser.Part);
        Assert.Equal(8, _browser.Pieces.Count);
        Assert.Empty(_browser.Costumes);
    }

    [Fact]
    public void ShowsEitherAPartOrTheCostumes()
    {
        _browser.ShowCostumes();
        Assert.True(_browser.ShowsCostumes);
        Assert.Empty(_browser.Pieces);
        Assert.Equal(10, _browser.Costumes.Count);

        _browser.Show(ClothesPart.Paws);
        Assert.False(_browser.ShowsCostumes);
        Assert.Empty(_browser.Costumes);
        Assert.Equal(6, _browser.Pieces.Count);
    }

    [Theory]
    [InlineData(ClothesPart.Head)]
    [InlineData(ClothesPart.Face)]
    [InlineData(ClothesPart.Neck)]
    [InlineData(ClothesPart.Body)]
    [InlineData(ClothesPart.Paws)]
    public void ShowsPiecesFromCheapToExpensive(ClothesPart part)
    {
        _browser.Show(part);

        List<int> prices = [.. _browser.Pieces.Select(info => new RondaSettings().ClothesPrices[info.Piece])];

        Assert.Equal(prices.Order(), prices);
    }

    [Fact]
    public void ShowsCostumesFromCheapToExpensive()
    {
        _browser.ShowCostumes();

        List<int> prices = [.. _browser.Costumes.Select(costume => costume.Pieces.Sum(piece => new RondaSettings().ClothesPrices[piece]))];

        Assert.Equal(prices.Order(), prices);
    }

    [Fact]
    public void AnotherPartStartsAtTheFirstPiece()
    {
        _browser.Show(ClothesPart.Body);
        _browser.Pager.ShowMore();

        _browser.ShowCostumes();

        Assert.Equal(0, _browser.Pager.Shift);
    }

    [Fact]
    public void ShowsAPieceHeGetsWhileItsPartIsOpen()
    {
        RondaSettings settings = new();
        Wardrobe wardrobe = new(new FakePetMemoryStore(), settings);
        ClothesBrowser browser = new(wardrobe, new RowPager(new FakeSystemAnimations(), settings));
        int changes = 0;
        browser.RowChanged += () => changes++;

        wardrobe.Receive(ClothesPiece.PartyHat);
        wardrobe.Receive(ClothesPiece.HotDog);

        Assert.Equal(1, changes);
        Assert.Equal(2, browser.Pager.Row.Count);
        Assert.Equal([ClothesPiece.Beanie, ClothesPiece.PartyHat], browser.Pieces.Select(info => info.Piece));
    }
}
