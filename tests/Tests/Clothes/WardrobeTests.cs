using Core.Clothes;
using Core.Pet;
using Core.Settings;

using Tests.Pet;

namespace Tests.Clothes;

public class WardrobeTests
{
    private static readonly Costume WinterWalk = ClothesCatalog.Costumes[0];
    private static readonly RondaSettings OwnsAll = new() { StartingClothes = Enum.GetValues<ClothesPiece>().ToHashSet() };

    private readonly FakePetMemoryStore _store = new();

    private Wardrobe NewWardrobe(RondaSettings? settings = null) => new(_store, settings ?? OwnsAll);

    [Fact]
    public void StartsWithTheCollarTheTrailBootsAndTheBeanie()
    {
        Wardrobe wardrobe = NewWardrobe(new RondaSettings());

        Assert.Equal([ClothesPiece.Beanie], wardrobe.OwnedFor(ClothesPart.Head).Select(info => info.Piece));
        Assert.Empty(wardrobe.OwnedFor(ClothesPart.Face));
        Assert.Equal([ClothesPiece.Collar], wardrobe.OwnedFor(ClothesPart.Neck).Select(info => info.Piece));
        Assert.Empty(wardrobe.OwnedFor(ClothesPart.Body));
        Assert.Equal([ClothesPiece.TrailBoots], wardrobe.OwnedFor(ClothesPart.Paws).Select(info => info.Piece));
        Assert.Empty(wardrobe.OwnedCostumes());
        Assert.True(wardrobe.WearsNothing);
    }

    [Fact]
    public void PutsAPieceOnAndTakesItOffAgain()
    {
        Wardrobe wardrobe = NewWardrobe();

        wardrobe.PutOnOrTakeOff(ClothesPiece.Collar);
        Assert.Equal(new ClothesItem(ClothesPiece.Collar), wardrobe.WornOn(ClothesPart.Neck));

        wardrobe.PutOnOrTakeOff(ClothesPiece.Collar);
        Assert.True(wardrobe.WearsNothing);
    }

    [Fact]
    public void WearsOnePiecePerPart()
    {
        Wardrobe wardrobe = NewWardrobe();
        wardrobe.PutOnOrTakeOff(ClothesPiece.TrailBoots);
        wardrobe.PutOnOrTakeOff(ClothesPiece.Collar);

        wardrobe.PutOnOrTakeOff(ClothesPiece.Scarf);

        Assert.False(wardrobe.Wears(ClothesPiece.Collar));
        Assert.True(wardrobe.Wears(ClothesPiece.Scarf));
        Assert.True(wardrobe.Wears(ClothesPiece.TrailBoots));
    }

    [Fact]
    public void DoesNotPutOnWhatHeDoesNotOwn()
    {
        Wardrobe wardrobe = NewWardrobe(new RondaSettings());

        wardrobe.PutOnOrTakeOff(ClothesPiece.Scarf);
        wardrobe.PutOn(WinterWalk);

        Assert.True(wardrobe.WearsNothing);
    }

    [Fact]
    public void ShowsACostumeOnlyOnceHeOwnsAllItsPieces()
    {
        ClothesPiece[] biker = [ClothesPiece.Bandana, ClothesPiece.BomberJacket];

        Assert.Empty(NewWardrobe(new RondaSettings { StartingClothes = biker.Take(1).ToHashSet() }).OwnedCostumes());
        Assert.Equal([CostumeName.Biker], NewWardrobe(new RondaSettings { StartingClothes = biker.ToHashSet() }).OwnedCostumes().Select(costume => costume.Name));
    }

    [Fact]
    public void KeepsWhatWasBoughtAfterARestart()
    {
        NewWardrobe(new RondaSettings()).Receive(ClothesPiece.Scarf);

        Wardrobe afterRestart = NewWardrobe(new RondaSettings());
        afterRestart.PutOnOrTakeOff(ClothesPiece.Scarf);

        Assert.True(afterRestart.Wears(ClothesPiece.Scarf));
        Assert.True(NewWardrobe(new RondaSettings()).Wears(ClothesPiece.Scarf));
    }

    [Fact]
    public void GetsSeveralPiecesInOneGo()
    {
        Wardrobe wardrobe = NewWardrobe(new RondaSettings());
        int changes = 0;
        wardrobe.Changed += () => changes++;

        wardrobe.Receive(ClothesPiece.Beanie, ClothesPiece.Scarf, ClothesPiece.PufferVest);

        Assert.Equal(1, changes);
        Assert.Equal(1, _store.Saves);
        Assert.Equal([ClothesPiece.Scarf, ClothesPiece.PufferVest], _store.Saved.Bought.Order());

        wardrobe.Receive(ClothesPiece.Beanie, ClothesPiece.Scarf);

        Assert.Equal(1, changes);
        Assert.Equal(1, _store.Saves);
    }

    [Fact]
    public void KeepsTheColourPickedBeforeHeOwnedThePiece()
    {
        Wardrobe wardrobe = NewWardrobe(new RondaSettings());

        wardrobe.PickColour(ClothesPiece.Scarf, ClothesColour.Charcoal);
        Assert.True(wardrobe.WearsNothing);

        wardrobe.Receive(ClothesPiece.Scarf);
        wardrobe.PutOnOrTakeOff(ClothesPiece.Scarf);

        Assert.Equal(new ClothesItem(ClothesPiece.Scarf, ClothesColour.Charcoal), wardrobe.WornOn(ClothesPart.Neck));
    }

    [Fact]
    public void ACostumeReplacesEverythingHeWears()
    {
        Wardrobe wardrobe = NewWardrobe();
        wardrobe.PutOnOrTakeOff(ClothesPiece.Visor);
        wardrobe.PickColour(ClothesPiece.Beanie, ClothesColour.Charcoal);

        wardrobe.PutOn(WinterWalk);

        Assert.True(wardrobe.Wears(WinterWalk));
        Assert.Null(wardrobe.WornOn(ClothesPart.Face));
        Assert.Equal(ClothesColour.Mustard, wardrobe.ColourOf(ClothesPiece.Beanie));
    }

    [Fact]
    public void ACostumeWithAPieceInAnotherColourIsNoLongerThatCostume()
    {
        Wardrobe wardrobe = NewWardrobe();
        wardrobe.PutOn(WinterWalk);

        wardrobe.PickColour(ClothesPiece.Scarf, ClothesColour.Charcoal);

        Assert.False(wardrobe.Wears(WinterWalk));
    }

    [Fact]
    public void PickingAColourDoesNotPutThePieceOn()
    {
        Wardrobe wardrobe = NewWardrobe();
        int changes = 0;
        wardrobe.Changed += () => changes++;

        wardrobe.PickColour(ClothesPiece.Raincoat, ClothesColour.Navy);
        Assert.True(wardrobe.WearsNothing);
        Assert.Equal(1, changes);

        wardrobe.PutOnOrTakeOff(ClothesPiece.Raincoat);
        Assert.Equal(new ClothesItem(ClothesPiece.Raincoat, ClothesColour.Navy), wardrobe.WornOn(ClothesPart.Body));
    }

    [Fact]
    public void IgnoresAColourThePieceDoesNotHave()
    {
        Wardrobe wardrobe = NewWardrobe();

        wardrobe.PickColour(ClothesPiece.Beanie, ClothesColour.Navy);

        Assert.Equal(ClothesColour.Mustard, wardrobe.ColourOf(ClothesPiece.Beanie));
    }

    [Fact]
    public void TakesEverythingOff()
    {
        Wardrobe wardrobe = NewWardrobe();
        wardrobe.PutOn(WinterWalk);

        wardrobe.TakeAllOff();

        Assert.True(wardrobe.WearsNothing);
        Assert.Empty(_store.Saved.Wears);
    }

    [Fact]
    public void RemembersWhatHeWearsAfterARestart()
    {
        Wardrobe wardrobe = NewWardrobe();
        wardrobe.PickColour(ClothesPiece.Beanie, ClothesColour.Charcoal);
        wardrobe.PutOnOrTakeOff(ClothesPiece.Beanie);

        Wardrobe afterRestart = NewWardrobe();

        Assert.Equal(new ClothesItem(ClothesPiece.Beanie, ClothesColour.Charcoal), afterRestart.WornOn(ClothesPart.Head));
        Assert.Equal(ClothesColour.Charcoal, afterRestart.ColourOf(ClothesPiece.Beanie));
    }

    [Fact]
    public void KeepsHisLastMealWhenHeChangesClothes()
    {
        DateTimeOffset meal = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        Wardrobe wardrobe = NewWardrobe();
        _store.Save(new PetMemory { LastMealAt = meal });

        wardrobe.PutOnOrTakeOff(ClothesPiece.Collar);

        Assert.Equal(meal, _store.Saved.LastMealAt);
    }

    [Fact]
    public void LeavesOutSavedClothesHeDoesNotOwnOrThatDoNotFitTogether()
    {
        _store.Save(new PetMemory
        {
            Wears =
            [
                new ClothesItem(ClothesPiece.Collar),
                new ClothesItem(ClothesPiece.Collar),
                new ClothesItem(ClothesPiece.HotDog),
                new ClothesItem(ClothesPiece.Beanie, ClothesColour.Navy),
            ],
        });

        Wardrobe wardrobe = NewWardrobe(new RondaSettings());

        Assert.True(wardrobe.Wears(ClothesPiece.Collar));
        Assert.False(wardrobe.Wears(ClothesPiece.HotDog));
        Assert.False(wardrobe.Wears(ClothesPiece.Beanie));
    }
}
