using Core.Pet;
using Core.Shop;

using Tests.Pet;

namespace Tests.Shop;

public class BonesTests
{
    private readonly FakePetMemoryStore _store = new();

    [Fact]
    public void StartsWithNone()
    {
        Assert.Equal(0, new Bones(_store).Count);
    }

    [Fact]
    public void RemembersThemAfterARestart()
    {
        new Bones(_store).Add(9);

        Assert.Equal(9, new Bones(_store).Count);
    }

    [Fact]
    public void DoesNotSpendMoreThanThereAre()
    {
        Bones bones = new(_store);
        bones.Add(2);

        Assert.False(bones.TrySpend(3));
        Assert.Equal(2, bones.Count);

        Assert.True(bones.TrySpend(2));
        Assert.Equal(0, bones.Count);
    }

    [Fact]
    public void TellsOnceWhenBonesAreSpent()
    {
        Bones bones = new(_store);
        List<int> countsWhenSpent = [];
        bones.Spent += () => countsWhenSpent.Add(bones.Count);

        bones.Add(5);
        Assert.False(bones.TrySpend(6));
        Assert.Empty(countsWhenSpent);

        Assert.True(bones.TrySpend(3));
        Assert.Equal([2], countsWhenSpent);
    }

    [Fact]
    public void KeepsHisLastMeal()
    {
        DateTimeOffset meal = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        Bones bones = new(_store);
        _store.Save(new PetMemory { LastMealAt = meal });

        bones.Add(1);

        Assert.Equal(meal, _store.Saved.LastMealAt);
    }
}
