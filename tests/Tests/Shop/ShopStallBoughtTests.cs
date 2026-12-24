using Core.Clothes;
using Core.Settings;
using Core.Shop;

using Tests.Menu.Scene;
using Tests.Pet;

namespace Tests.Shop;

public class ShopStallBoughtTests
{
    private readonly Wardrobe _wardrobe;
    private readonly Bones _bones;
    private readonly ShopStall _stall;
    private readonly List<IReadOnlyList<ClothesItem>> _bought = [];

    public ShopStallBoughtTests()
    {
        RondaSettings settings = new();
        FakePetMemoryStore store = new();
        _wardrobe = new Wardrobe(store, settings);
        _bones = new Bones(store);
        _stall = new ShopStall(_wardrobe, _bones, new RowPager(new FakeSystemAnimations(), settings), settings);
        _stall.Bought += _bought.Add;
    }

    [Fact]
    public void TellsWhichPieceWasBoughtInItsPickedColour()
    {
        _bones.Add(3);
        _stall.Show(ClothesPart.Neck);
        _stall.Pick(ClothesPiece.Scarf);
        _wardrobe.PickColour(ClothesPiece.Scarf, ClothesColour.Charcoal);

        _stall.BuyOrWear();

        Assert.Equal([new ClothesItem(ClothesPiece.Scarf, ClothesColour.Charcoal)], Assert.Single(_bought));
    }

    [Fact]
    public void TellsOnlyTheNewPiecesOfACostumeInItsOrderAndColours()
    {
        _wardrobe.PickColour(ClothesPiece.Scarf, ClothesColour.Charcoal);
        _bones.Add(10);
        _stall.ShowCostumes();

        _stall.BuyOrWear();

        Assert.Equal(CostumeName.WinterWalk, _stall.PickedCostume?.Name);
        Assert.Equal(
            [new ClothesItem(ClothesPiece.Scarf, ClothesColour.Mustard), new ClothesItem(ClothesPiece.PufferVest, ClothesColour.Green)],
            Assert.Single(_bought));
    }

    [Fact]
    public void PuttingItOnAndTakingItOffTellsNothing()
    {
        _bones.Add(4);
        _stall.BuyOrWear();
        _bought.Clear();
        Assert.Equal(Offer.Yours, _stall.Offer);

        _stall.BuyOrWear();
        _stall.BuyOrWear();

        Assert.Empty(_bought);
    }

    [Fact]
    public void NotAffordingItTellsNothing()
    {
        _stall.Pick(ClothesPiece.Cone);
        Assert.Equal(Offer.CantAfford, _stall.Offer);

        _stall.BuyOrWear();

        Assert.Empty(_bought);
    }
}
