using Core.Clothes;
using Core.Pet;

using Tests.Pet;

namespace Tests.Clothes;

public class CoatChoiceTests
{
    private readonly FakePetMemoryStore _store = new();

    [Fact]
    public void StartsBlue()
    {
        Assert.Equal(Coat.Blue, new CoatChoice(_store, hasSilver: true).Coat);
    }

    [Fact]
    public void RemembersTheCoatAfterARestart()
    {
        new CoatChoice(_store, hasSilver: true).Pick(Coat.Silver);

        Assert.Equal(Coat.Silver, new CoatChoice(_store, hasSilver: true).Coat);
    }

    [Fact]
    public void IsBlueWithoutTheSilverPicturesAndKeepsWhatWasSaved()
    {
        _store.Save(new PetMemory { Coat = Coat.Silver });

        CoatChoice choice = new(_store, hasSilver: false);
        choice.Pick(Coat.Silver);

        Assert.False(choice.CanChoose);
        Assert.Equal(Coat.Blue, choice.Coat);
        Assert.Equal(Coat.Silver, _store.Saved.Coat);
    }

    [Fact]
    public void ChangesOnceWhenTheSameCoatIsPickedTwice()
    {
        CoatChoice choice = new(_store, hasSilver: true);
        List<Coat> shown = [];
        choice.Changed += () => shown.Add(choice.Coat);

        choice.Pick(Coat.Blue);
        choice.Pick(Coat.Silver);
        choice.Pick(Coat.Silver);

        Assert.Equal([Coat.Silver], shown);
        Assert.Equal(1, _store.Saves);
    }

    [Fact]
    public void KeepsEverythingElseThatIsSaved()
    {
        CoatChoice choice = new(_store, hasSilver: true);
        PetMemory before = new() { Bones = 7, Snacks = 2, Wears = [new ClothesItem(ClothesPiece.Collar)], Bought = [ClothesPiece.Scarf] };
        _store.Save(before);

        choice.Pick(Coat.Silver);

        Assert.Equal(before with { Coat = Coat.Silver }, _store.Saved);
    }
}
