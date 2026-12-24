using Core.Clothes;
using Core.Settings;
using Core.Shop;

using Tests.Menu.Scene;
using Tests.Pet;

namespace Tests.Shop;

public class ShopStallTests
{
    private readonly FakePetMemoryStore _store = new();
    private readonly Wardrobe _wardrobe;
    private readonly Bones _bones;
    private readonly ShopStall _stall;

    public ShopStallTests()
    {
        RondaSettings settings = new();
        _wardrobe = new Wardrobe(_store, settings);
        _bones = new Bones(_store);
        _stall = new ShopStall(_wardrobe, _bones, new RowPager(new FakeSystemAnimations(), settings), settings);
    }

    [Fact]
    public void SellsEveryPieceOnOneShelf()
    {
        Assert.Equal(
            Enum.GetValues<ClothesPiece>().Order(),
            ShopShelves.All.SelectMany(ShopShelves.PiecesOn).Select(info => info.Piece).Order());
    }

    [Fact]
    public void KeepsTheVisorAndTheGlassesUnderHeadAtTheFacePrice()
    {
        Assert.Equal([4, 4, 4, 3, 3, 4, 4, 4, 3], _stall.Pieces.Select(_stall.PriceOf));
        Assert.Equal([ClothesPiece.Visor, ClothesPiece.NewYearGlasses, ClothesPiece.SixSevenGlasses], _stall.Pieces.Where(info => info.Part == ClothesPart.Face).Select(info => info.Piece));
    }

    [Theory]
    [InlineData(ClothesPart.Neck, ClothesPiece.Scarf, 3)]
    [InlineData(ClothesPart.Body, ClothesPiece.HotDog, 7)]
    [InlineData(ClothesPart.Paws, ClothesPiece.RainBoots, 3)]
    public void BuysWithExactlyEnoughBones(ClothesPart shelf, ClothesPiece piece, int price)
    {
        _stall.Show(shelf);
        _stall.Pick(piece);
        _bones.Add(price);
        Assert.Equal(Offer.Buy, _stall.Offer);

        _stall.BuyOrWear();

        Assert.Equal(0, _bones.Count);
        Assert.Equal(Offer.Yours, _stall.Offer);
        Assert.True(_wardrobe.WearsNothing);
        Assert.Contains(piece, _store.Saved.Bought);
        Assert.Equal(0, _store.Saved.Bones);
    }

    [Fact]
    public void DoesNotSellWithOneBoneTooFew()
    {
        _stall.Show(ClothesPart.Body);
        _bones.Add(6);

        _stall.BuyOrWear();

        Assert.Equal(Offer.CantAfford, _stall.Offer);
        Assert.Equal(1, _stall.MissingBones);
        Assert.Equal(6, _bones.Count);
        Assert.False(_wardrobe.Owns(ClothesPiece.PufferVest));
    }

    [Fact]
    public void PaysOnlyOnceForAPiece()
    {
        _stall.Show(ClothesPart.Body);
        _bones.Add(20);

        _stall.BuyOrWear();
        _stall.BuyOrWear();
        Assert.Equal(13, _bones.Count);
        Assert.True(_wardrobe.Wears(ClothesPiece.PufferVest));

        _stall.BuyOrWear();
        Assert.Equal(13, _bones.Count);
        Assert.True(_wardrobe.WearsNothing);
    }

    [Fact]
    public void ACostumeShowsOnceItsLastPieceIsBought()
    {
        _bones.Add(10);
        _stall.Show(ClothesPart.Neck);
        _stall.Pick(ClothesPiece.Bandana);
        _stall.BuyOrWear();
        Assert.Empty(_wardrobe.OwnedCostumes());

        _stall.Show(ClothesPart.Body);
        _stall.Pick(ClothesPiece.BomberJacket);
        _stall.BuyOrWear();

        Assert.Equal([CostumeName.Biker], _wardrobe.OwnedCostumes().Select(costume => costume.Name));
    }

    [Fact]
    public void HeTriesThePickedPieceOnWithHisOwnClothes()
    {
        _wardrobe.PutOnOrTakeOff(ClothesPiece.Collar);
        _wardrobe.PutOnOrTakeOff(ClothesPiece.TrailBoots);
        _stall.Show(ClothesPart.Neck);
        _stall.Pick(ClothesPiece.Scarf);
        _wardrobe.PickColour(ClothesPiece.Scarf, ClothesColour.Charcoal);

        Assert.Equal([new ClothesItem(ClothesPiece.TrailBoots), new ClothesItem(ClothesPiece.Scarf, ClothesColour.Charcoal)], _stall.TriesOn);
        Assert.True(_wardrobe.Wears(ClothesPiece.Collar));
        Assert.False(_wardrobe.Wears(ClothesPiece.Scarf));
    }

    [Fact]
    public void ComingForHisFaceShowsTheVisor()
    {
        _stall.Show(ClothesPart.Face);

        Assert.Equal(ClothesPart.Head, _stall.Shelf);
        Assert.Equal(ClothesPiece.Visor, _stall.Picked?.Piece);
        Assert.True(_stall.Pager.IsInView(3));
    }

    [Fact]
    public void KeepsThePickWhenItsShelfIsOpenedAgain()
    {
        _stall.Pick(ClothesPiece.Cone);

        _stall.Show(ClothesPart.Head);

        Assert.Equal(ClothesPiece.Cone, _stall.Picked?.Piece);
    }

    [Fact]
    public void WhatHeOwnsIsNotForSale()
    {
        Assert.DoesNotContain(_stall.Pieces, info => info.Piece == ClothesPiece.Beanie);

        _stall.Pick(ClothesPiece.Beanie);

        Assert.Equal(ClothesPiece.PropellerHat, _stall.Picked?.Piece);
    }

    [Fact]
    public void ABoughtPieceLeavesTheShelfButStaysPickedUntilAnotherShelfOpens()
    {
        int shelfChanges = 0;
        _stall.ShelfChanged += () => shelfChanges++;
        _bones.Add(4);

        _stall.BuyOrWear();

        Assert.Equal(1, shelfChanges);
        Assert.DoesNotContain(_stall.Pieces, info => info.Piece == ClothesPiece.PropellerHat);
        Assert.Equal(_stall.Pieces.Count, _stall.Pager.Row.Count);
        Assert.Equal(ClothesPiece.PropellerHat, _stall.Picked?.Piece);

        _stall.Show(ClothesPart.Neck);
        _stall.Show(ClothesPart.Head);

        Assert.Equal(_stall.Pieces[0], _stall.Picked);
    }

    [Fact]
    public void ASoldOutShelfHasNothingToPickAndHeWearsHisOwnClothes()
    {
        _wardrobe.PutOnOrTakeOff(ClothesPiece.Collar);
        _wardrobe.Receive([.. ShopShelves.PiecesOn(ClothesPart.Paws).Select(info => info.Piece)]);
        Assert.False(_stall.IsSoldOut);
        int saves = _store.Saves;

        _stall.Show(ClothesPart.Paws);
        _stall.BuyOrWear();

        Assert.True(_stall.IsSoldOut);
        Assert.False(_stall.HasPicked);
        Assert.Equal(_wardrobe.Worn, _stall.TriesOn);
        Assert.Equal(saves, _store.Saves);
    }

    [Fact]
    public void PicksOnlyWhatIsOnTheOpenShelf()
    {
        _stall.Pick(ClothesPiece.HotDog);

        Assert.Equal(ClothesPiece.PropellerHat, _stall.Picked?.Piece);
    }
}
