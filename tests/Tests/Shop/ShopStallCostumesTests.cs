using Core.Clothes;
using Core.Settings;
using Core.Shop;

using Tests.Menu.Scene;
using Tests.Pet;

namespace Tests.Shop;

public class ShopStallCostumesTests
{
    private static readonly Costume WinterWalk = Named(CostumeName.WinterWalk);
    private static readonly Costume NewYear = Named(CostumeName.NewYear);
    private static readonly Costume Biker = Named(CostumeName.Biker);

    private readonly FakePetMemoryStore _store = new();
    private readonly Wardrobe _wardrobe;
    private readonly Bones _bones;
    private readonly ShopStall _stall;

    public ShopStallCostumesTests()
    {
        RondaSettings settings = new();
        _wardrobe = new Wardrobe(_store, settings);
        _bones = new Bones(_store);
        _stall = new ShopStall(_wardrobe, _bones, new RowPager(new FakeSystemAnimations(), settings), settings);
        _stall.ShowCostumes();
    }

    [Fact]
    public void OpensWithTheCheapestOfAllTenCostumesPicked()
    {
        Assert.True(_stall.ShowsCostumes);
        Assert.Equal(
            [CostumeName.WinterWalk, CostumeName.Cyber, CostumeName.RainyDay, CostumeName.Biker, CostumeName.NewYear, CostumeName.SnackTime, CostumeName.Military, CostumeName.Brainrot, CostumeName.Mafia, CostumeName.Astronaut],
            _stall.Costumes.Select(costume => costume.Name));
        Assert.Empty(_stall.Pieces);
        Assert.Equal(WinterWalk, _stall.PickedCostume);
        Assert.Null(_stall.Picked);
        Assert.Equal(ClothesRow.ForCostumes(10), _stall.Pager.Row);
    }

    [Fact]
    public void LeavesTheCostumesForAPartsShelf()
    {
        _stall.Show(ClothesPart.Paws);

        Assert.False(_stall.ShowsCostumes);
        Assert.Empty(_stall.Costumes);
        Assert.Null(_stall.PickedCostume);
        Assert.Equal(ClothesPiece.RainBoots, _stall.Picked?.Piece);
    }

    [Fact]
    public void KeepsThePickWhenTheCostumesAreOpenedAgain()
    {
        _stall.Pick(Biker);

        _stall.ShowCostumes();

        Assert.Equal(Biker, _stall.PickedCostume);
    }

    [Fact]
    public void PicksACostumeOnlyWhileTheCostumesShow()
    {
        _stall.Pick(ClothesPiece.Cone);
        Assert.Null(_stall.Picked);

        _stall.Show(ClothesPart.Head);
        _stall.Pick(Biker);
        Assert.Null(_stall.PickedCostume);
    }

    [Fact]
    public void ACostumeCostsAFifthLessThanThePiecesHeDoesNotOwn()
    {
        Assert.Equal([6, 6, 7, 9, 10, 14, 22, 24, 26, 26], _stall.Costumes.Select(_stall.PriceOf));
    }

    [Theory]
    [InlineData(new ClothesPiece[0], 0, 10)]
    [InlineData(new[] { ClothesPiece.TuxedoBowTie }, 1, 7)]
    [InlineData(new[] { ClothesPiece.TuxedoBowTie, ClothesPiece.PartyHat }, 2, 5)]
    public void ThePriceGoesDownWithEachPieceHeOwnsAndTheLastOneHasNoDiscount(ClothesPiece[] owned, int count, int price)
    {
        _wardrobe.Receive(owned);
        _stall.Pick(NewYear);

        Assert.Equal(count, _wardrobe.CountOwned(NewYear));
        Assert.Equal(price, _stall.PriceOf(NewYear));
        Assert.Equal(price, _stall.Price);
        Assert.Equal(Offer.CantAfford, _stall.Offer);
    }

    [Fact]
    public void BuysWithExactlyEnoughBones()
    {
        _bones.Add(6);
        Assert.Equal(Offer.Buy, _stall.Offer);

        _stall.BuyOrWear();

        Assert.Equal(0, _bones.Count);
        Assert.Equal(Offer.Yours, _stall.Offer);
        Assert.True(_wardrobe.WearsNothing);
        Assert.Equal([ClothesPiece.Scarf, ClothesPiece.PufferVest], _store.Saved.Bought.Order());
        Assert.Equal(0, _store.Saved.Bones);
    }

    [Fact]
    public void DoesNotSellWithOneBoneTooFew()
    {
        _bones.Add(5);
        int saves = _store.Saves;

        _stall.BuyOrWear();

        Assert.Equal(Offer.CantAfford, _stall.Offer);
        Assert.Equal(1, _stall.MissingBones);
        Assert.Equal(5, _bones.Count);
        Assert.Equal(2, _wardrobe.CountOwned(WinterWalk));
        Assert.Equal(saves, _store.Saves);
    }

    [Fact]
    public void SavesTheBonesOnceAndAllThePiecesOnce()
    {
        _bones.Add(10);
        _stall.Pick(NewYear);
        int saves = _store.Saves;
        int bonesChanges = 0;
        int clothesChanges = 0;
        _bones.Changed += () => bonesChanges++;
        _wardrobe.Changed += () => clothesChanges++;

        _stall.BuyOrWear();

        Assert.True(_wardrobe.Owns(NewYear));
        Assert.Equal(1, bonesChanges);
        Assert.Equal(1, clothesChanges);
        Assert.Equal(2, _store.Saves - saves);
    }

    [Fact]
    public void PaysOnlyOnceThenPutsTheCostumeOnAndTakesItOff()
    {
        _bones.Add(16);

        _stall.BuyOrWear();
        Assert.Equal(10, _bones.Count);
        Assert.False(_stall.WearsPicked);

        _stall.BuyOrWear();
        Assert.True(_stall.WearsPicked);
        Assert.True(_wardrobe.Wears(WinterWalk));

        _stall.BuyOrWear();
        Assert.False(_stall.WearsPicked);
        Assert.True(_wardrobe.WearsNothing);
        Assert.Equal(10, _bones.Count);
    }

    [Fact]
    public void ABoughtCostumeLeavesTheShelfButStaysPicked()
    {
        _bones.Add(10);

        _stall.BuyOrWear();

        Assert.DoesNotContain(WinterWalk, _stall.Costumes);
        Assert.Equal(ClothesRow.ForCostumes(9), _stall.Pager.Row);
        Assert.Equal(WinterWalk, _stall.PickedCostume);
    }

    [Fact]
    public void ACostumeHeHasEveryPieceOfIsNotForSale()
    {
        _stall.Show(ClothesPart.Head);
        _wardrobe.Receive([.. WinterWalk.Pieces]);

        _stall.ShowCostumes();

        Assert.DoesNotContain(WinterWalk, _stall.Costumes);
        Assert.Equal(_stall.Costumes[0], _stall.PickedCostume);
    }

    [Fact]
    public void HeTriesOnTheCostumeWithoutHisOwnClothes()
    {
        _wardrobe.PutOnOrTakeOff(ClothesPiece.Collar);
        _wardrobe.PutOnOrTakeOff(ClothesPiece.TrailBoots);
        _wardrobe.PickColour(ClothesPiece.PartyHat, ClothesColour.Silver);

        _stall.Pick(NewYear);

        Assert.Equal(NewYear.Items, _stall.TriesOn);
        Assert.Equal([new ClothesItem(ClothesPiece.Collar), new ClothesItem(ClothesPiece.TrailBoots)], _wardrobe.Worn);
    }

    [Fact]
    public void APieceFromAnotherShelfLowersThePriceOfEveryCostumeWithIt()
    {
        _bones.Add(5);
        _stall.Show(ClothesPart.Body);
        _stall.Pick(ClothesPiece.Harness);
        _stall.BuyOrWear();

        _stall.ShowCostumes();

        Assert.Equal([2, 6, 7, 9, 10, 14, 22, 24, 26, 26], _stall.Costumes.Select(_stall.PriceOf));
    }

    private static Costume Named(CostumeName name)
    {
        return ClothesCatalog.Costumes.First(costume => costume.Name == name);
    }
}
