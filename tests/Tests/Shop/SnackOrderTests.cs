using Core.Pet;
using Core.Shop;
using Core.Snacks;

using Tests.Tricks;

namespace Tests.Shop;

public class SnackOrderTests
{
    [Fact]
    public void BuysWithExactlyEnoughBonesAndKeepsTheAmount()
    {
        (TrickScene scene, SnackStock stock, SnackOrder order) = Open(bones: 3);
        order.More();
        order.More();
        Assert.Equal((3, 9), (order.Price, order.Snacks));

        order.Buy();

        Assert.Equal(0, scene.Bones.Count);
        Assert.Equal(9, stock.Count);
        PetMemory saved = scene.Store.Saved;
        Assert.Equal((0, 9), (saved.Bones, saved.Snacks));
        Assert.Equal(3, order.Price);
        Assert.Equal(3, order.MissingBones);
    }

    [Fact]
    public void BuysNothingWithOneBoneTooFew()
    {
        (TrickScene scene, SnackStock stock, SnackOrder order) = Open(bones: 3);
        order.More();
        order.More();
        Assert.True(scene.Bones.TrySpend(1));
        Assert.False(order.CanBuy);
        Assert.Equal(1, order.MissingBones);

        order.Buy();

        Assert.Equal(2, scene.Bones.Count);
        Assert.True(stock.IsEmpty);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(4, 4)]
    [InlineData(20, 9)]
    public void MoreStopsAtNineAndAtTheBonesYouHave(int bones, int most)
    {
        SnackOrder order = Open(bones).Order;

        for (int i = 0; i < 20; i++)
        {
            order.More();
        }

        Assert.Equal(most, order.Price);
        Assert.False(order.CanAskForMore);
    }

    [Fact]
    public void LessStopsAtOne()
    {
        SnackOrder order = Open(bones: 5).Order;
        order.More();
        Assert.True(order.CanAskForLess);

        order.Less();
        order.Less();

        Assert.Equal(1, order.Price);
        Assert.False(order.CanAskForLess);
    }

    [Fact]
    public void GoesBackToOneWhenTheMenuOpens()
    {
        (TrickScene scene, _, SnackOrder order) = Open(bones: 5);
        order.More();
        scene.Menu.Close();
        int changes = 0;
        order.Changed += () => changes++;

        scene.Menu.Open();

        Assert.Equal(1, order.Price);
        Assert.Equal(1, changes);
    }

    private static (TrickScene Scene, SnackStock Stock, SnackOrder Order) Open(int bones)
    {
        TrickScene scene = new(bones);
        SnackStock stock = new(scene.Store);
        SnackOrder order = new(scene.Bones, stock, scene.Menu, scene.Settings);
        scene.Menu.Open();
        return (scene, stock, order);
    }
}
