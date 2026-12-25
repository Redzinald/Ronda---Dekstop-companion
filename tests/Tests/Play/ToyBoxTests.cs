using Core.Pet;
using Core.Play;
using Core.Saving;
using Core.Settings;
using Core.Shop;

using Tests.Pet;
using Tests.Saving;

namespace Tests.Play;

public class ToyBoxTests
{
    private readonly RondaSettings _settings = new();

    private ToyBox Open(FakePetMemoryStore store)
    {
        return new ToyBox(store, new Bones(store), _settings);
    }

    [Fact]
    public void BuyingTakesFiveBonesOnceAndIsSaved()
    {
        FakePetMemoryStore store = new(new PetMemory { Bones = 12 });
        ToyBox toys = Open(store);

        toys.Buy(Toy.TennisBall);
        toys.Buy(Toy.TennisBall);

        Assert.True(toys.Owns(Toy.TennisBall));
        Assert.Equal(7, store.Saved.Bones);
        Assert.Equal([Toy.TennisBall], store.Saved.ToysBought);
        Assert.True(Open(store).Owns(Toy.TennisBall));
    }

    [Fact]
    public void BuysNothingWithOneBoneTooFew()
    {
        FakePetMemoryStore store = new(new PetMemory { Bones = 4 });
        ToyBox toys = Open(store);

        toys.Buy(Toy.TennisBall);

        Assert.False(toys.Owns(Toy.TennisBall));
        Assert.Equal(4, store.Saved.Bones);
        Assert.Empty(store.Saved.ToysBought);
    }

    [Fact]
    public void StartsWithoutABall()
    {
        FakePetMemoryStore store = new();
        ToyBox toys = Open(store);

        toys.Next();

        Assert.True(toys.HasNone);
        Assert.Null(toys.Picked);
        Assert.Equal(0, store.Saves);
    }

    [Fact]
    public void TheFirstBoughtBallIsPickedAtOnce()
    {
        FakePetMemoryStore store = new(new PetMemory { Bones = 5 });
        ToyBox toys = Open(store);

        toys.Buy(Toy.TennisBall);

        Assert.False(toys.HasNone);
        Assert.False(toys.CanSwap);
        Assert.Equal(Toy.TennisBall, toys.Picked);
        Assert.Equal(Toy.TennisBall, store.Saved.Toy);
    }

    [Fact]
    public void NextGoesThroughTheToysHeOwnsAndBackToTheFirst()
    {
        ToyBox toys = Open(new FakePetMemoryStore(new PetMemory { ToysBought = [Toy.RedBall, Toy.TennisBall] }));
        Assert.True(toys.CanSwap);

        toys.Next();
        Assert.Equal(Toy.TennisBall, toys.Picked);

        toys.Next();
        Assert.Equal(Toy.RedBall, toys.Picked);
    }

    [Fact]
    public void APickedToyHeDoesNotOwnBecomesOneHeOwns()
    {
        Assert.Null(Open(new FakePetMemoryStore(new PetMemory { Toy = Toy.TennisBall })).Picked);
        Assert.Equal(Toy.TennisBall, Open(new FakePetMemoryStore(new PetMemory { Toy = Toy.RedBall, ToysBought = [Toy.TennisBall] })).Picked);
    }

    [Fact]
    public void ThePickSurvivesARestart()
    {
        using TempSaveFolder folder = new();
        folder.Write("pet.json", """{ "bones": 5 }""");
        JsonPetMemoryStore store = folder.OpenPet();
        ToyBox toys = new(store, new Bones(store), _settings);
        toys.Buy(Toy.TennisBall);

        JsonPetMemoryStore reopened = folder.OpenPet();
        ToyBox next = new(reopened, new Bones(reopened), _settings);

        Assert.Equal(Toy.TennisBall, next.Picked);
        Assert.Equal(0, reopened.Load().Bones);
    }

    [Fact]
    public void AnOldSaveHasNoBall()
    {
        using TempSaveFolder folder = new();
        folder.Write("pet.json", """{ "bones": 7, "bought": [ "Scarf" ] }""");
        JsonPetMemoryStore store = folder.OpenPet();
        ToyBox toys = new(store, new Bones(store), _settings);

        Assert.Empty(toys.Owned);
        Assert.Null(toys.Picked);
        Assert.Equal(7, store.Load().Bones);
    }
}
