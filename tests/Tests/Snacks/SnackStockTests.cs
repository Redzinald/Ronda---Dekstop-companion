using Core.Pet;
using Core.Snacks;

using Tests.Pet;

namespace Tests.Snacks;

public class SnackStockTests
{
    private readonly FakePetMemoryStore _store = new(new PetMemory { Bones = 4 });

    [Fact]
    public void StartsWithNoneAndRemembersThemAfterARestart()
    {
        SnackStock stock = new(_store);
        Assert.True(stock.IsEmpty);

        stock.Add(9);
        stock.TakeOne();

        Assert.Equal(8, new SnackStock(_store).Count);
        Assert.Equal(4, _store.Saved.Bones);
    }

    [Fact]
    public void NeverGoesBelowNone()
    {
        SnackStock stock = new(_store);

        stock.TakeOne();

        Assert.Equal(0, stock.Count);
    }
}
