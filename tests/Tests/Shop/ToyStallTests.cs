using Core.Menu;
using Core.Play;
using Core.Shop;

using Tests.Tricks;

namespace Tests.Shop;

public class ToyStallTests
{
    private static (TrickScene Scene, MenuNavigation Navigation, ToyStall Stall) Open(int bones)
    {
        TrickScene scene = new(bones);
        MenuNavigation navigation = new(scene.Menu);
        ToyStall stall = new(new ToyBox(scene.Store, scene.Bones, scene.Settings), scene.Bones, navigation, scene.Settings);
        navigation.Show(ShopPage.Toys);
        return (scene, navigation, stall);
    }

    [Fact]
    public void OffersTheTennisBallForFiveBonesTheRopeForSixAndTheDuckForTen()
    {
        ToyStall stall = Open(bones: 5).Stall;

        Assert.Equal([Toy.TennisBall, Toy.Rope, Toy.Duck], stall.Toys);
        Assert.Equal(Toy.TennisBall, stall.Picked);
        Assert.Equal((Offer.Buy, 5), (stall.Offer, stall.Price));

        stall.Pick(Toy.Rope);
        Assert.Equal((Offer.CantAfford, 6), (stall.Offer, stall.Price));

        stall.Pick(Toy.Duck);
        Assert.Equal((Offer.CantAfford, 10), (stall.Offer, stall.Price));
    }

    [Fact]
    public void TellsHowManyBonesAreMissing()
    {
        (TrickScene scene, _, ToyStall stall) = Open(bones: 3);
        Assert.Equal((Offer.CantAfford, 2), (stall.Offer, stall.MissingBones));

        stall.Buy();

        Assert.Equal(3, scene.Bones.Count);
        Assert.Equal([Toy.TennisBall, Toy.Rope, Toy.Duck], stall.Toys);
    }

    [Fact]
    public void ABoughtToyLeavesTheShelfButStaysOnTheCounterUntilTheNextVisit()
    {
        (TrickScene scene, MenuNavigation navigation, ToyStall stall) = Open(bones: 21);

        stall.Buy();
        stall.Buy();

        Assert.Equal(16, scene.Bones.Count);
        Assert.Equal([Toy.Rope, Toy.Duck], stall.Toys);
        Assert.Equal((Toy.TennisBall, Offer.Yours), (stall.Picked, stall.Offer));
        Assert.False(stall.IsSoldOut);

        navigation.Show(MenuTab.Shop);
        navigation.Show(ShopPage.Toys);
        Assert.Equal((Toy.Rope, Offer.Buy), (stall.Picked, stall.Offer));

        stall.Buy();
        navigation.Show(MenuTab.Shop);
        navigation.Show(ShopPage.Toys);
        stall.Buy();
        navigation.Show(MenuTab.Shop);
        navigation.Show(ShopPage.Toys);

        Assert.Equal(0, scene.Bones.Count);
        Assert.Null(stall.Picked);
        Assert.True(stall.IsSoldOut);
    }
}
