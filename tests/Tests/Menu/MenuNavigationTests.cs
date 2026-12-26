using Core.Animation;
using Core.BoneFetch;
using Core.DragAndDrop;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Menu;

public class MenuNavigationTests
{
    private readonly PetMenu _menu;
    private readonly MenuNavigation _navigation;

    public MenuNavigationTests()
    {
        RondaSettings settings = new();
        FakeTimeProvider time = new();
        PetStateMachine pet = new();
        ClipCatalog clips = new(new Dictionary<string, ClipInfo> { [ClipNames.IdleLoop] = new(4) });
        ClipPlayer player = new(clips, settings, new Random(1));
        GrabAndDrop grabAndDrop = new(pet, new Drag(new Turning(settings), time, settings), new Fall(time, settings), player, clips, new BoneSpot(player, clips, new Turning(settings), settings), new Core.Rope.RopeSpot(player, clips, new Turning(settings), settings), new Core.Duck.DuckSpot(player, clips, new Turning(settings), settings), time, settings);
        _menu = new PetMenu(grabAndDrop, pet, settings);
        _navigation = new MenuNavigation(_menu);
    }

    [Fact]
    public void StartsOnCare()
    {
        Assert.Equal(MenuTab.Care, _navigation.Tab);
    }

    [Theory]
    [InlineData(MenuTab.Tricks)]
    [InlineData(MenuTab.Shop)]
    [InlineData(MenuTab.Clothes)]
    [InlineData(MenuTab.Stats)]
    [InlineData(MenuTab.Options)]
    public void EveryTabAndTheGearShowTheirPage(MenuTab tab)
    {
        _navigation.Show(tab);
        Assert.Equal(tab, _navigation.Tab);

        _navigation.Show(MenuTab.Care);
        Assert.Equal(MenuTab.Care, _navigation.Tab);
    }

    [Theory]
    [InlineData(MenuTab.Tricks)]
    [InlineData(MenuTab.Shop)]
    [InlineData(MenuTab.Options)]
    public void AlwaysOpensOnCare(MenuTab lastOpen)
    {
        _menu.Open();
        _navigation.Show(lastOpen);
        _menu.Close();

        _menu.Open();

        Assert.Equal(MenuTab.Care, _navigation.Tab);
    }

    [Fact]
    public void TellsOnlyAboutRealChanges()
    {
        int changes = 0;
        _navigation.Changed += () => changes++;

        _navigation.Show(MenuTab.Care);
        Assert.Equal(0, changes);

        _navigation.Show(MenuTab.Options);
        _navigation.Show(MenuTab.Options);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void TheShopTabAlwaysGoesToTheFrontPage()
    {
        _navigation.Show(MenuTab.Shop);
        Assert.True(_navigation.ShowsShopFront);

        _navigation.Show(ShopPage.Clothing);
        Assert.True(_navigation.ShowsShopClothing);
        _navigation.Show(MenuTab.Shop);
        Assert.True(_navigation.ShowsShopFront);

        _navigation.Show(ShopPage.Clothing);
        _navigation.Show(MenuTab.Stats);
        Assert.False(_navigation.ShowsShopClothing);
        _navigation.Show(MenuTab.Shop);
        Assert.True(_navigation.ShowsShopFront);
    }

    [Fact]
    public void ToysIsAPageOfTheShop()
    {
        _navigation.Show(ShopPage.Toys);

        Assert.Equal(MenuTab.Shop, _navigation.Tab);
        Assert.True(_navigation.ShowsShopToys);
        Assert.False(_navigation.ShowsShopFront);
        Assert.False(_navigation.ShowsShopClothing);
    }

    [Fact]
    public void AShopPageOpensTheShopFromAnotherTabInOneChange()
    {
        _navigation.Show(MenuTab.Clothes);
        int changes = 0;
        _navigation.Changed += () => changes++;

        _navigation.Show(ShopPage.Clothing);
        _navigation.Show(ShopPage.Clothing);

        Assert.Equal(MenuTab.Shop, _navigation.Tab);
        Assert.True(_navigation.ShowsShopClothing);
        Assert.Equal(1, changes);
    }
}
