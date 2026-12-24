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
        GrabAndDrop grabAndDrop = new(pet, new Drag(new Turning(settings), time, settings), new Fall(time, settings), player, clips, new BoneSpot(player, clips, new Turning(settings), settings), time, settings);
        _menu = new PetMenu(grabAndDrop, pet, settings);
        _navigation = new MenuNavigation(_menu);
    }

    [Fact]
    public void StartsOnInteractivesWithTheSoundPageReady()
    {
        Assert.Equal(MenuTab.Interactives, _navigation.Tab);
        Assert.Equal(OptionsPage.Sound, _navigation.OptionsPage);
    }

    [Theory]
    [InlineData(MenuTab.Stats)]
    [InlineData(MenuTab.Shop)]
    [InlineData(MenuTab.Clothes)]
    [InlineData(MenuTab.Options)]
    public void SwitchesBetweenTheTabs(MenuTab tab)
    {
        _navigation.Show(tab);
        Assert.Equal(tab, _navigation.Tab);

        _navigation.Show(MenuTab.Interactives);
        Assert.Equal(MenuTab.Interactives, _navigation.Tab);
    }

    [Theory]
    [InlineData(OptionsPage.Behaviour)]
    [InlineData(OptionsPage.Skin)]
    [InlineData(OptionsPage.Sound)]
    public void ShowsTheOptionsPageThatWasPicked(OptionsPage page)
    {
        _navigation.Show(MenuTab.Options);
        _navigation.Show(page);

        Assert.Equal(page, _navigation.OptionsPage);
    }

    [Fact]
    public void BackOnOptionsShowsTheLastPageThatWasOpen()
    {
        _navigation.Show(MenuTab.Options);
        _navigation.Show(OptionsPage.Skin);
        _navigation.Show(MenuTab.Interactives);
        _navigation.Show(MenuTab.Options);

        Assert.Equal(OptionsPage.Skin, _navigation.OptionsPage);
    }

    [Fact]
    public void AlwaysOpensOnInteractives()
    {
        _menu.Open();
        _navigation.Show(MenuTab.Options);
        _menu.Close();

        _menu.Open();

        Assert.Equal(MenuTab.Interactives, _navigation.Tab);
    }

    [Fact]
    public void KeepsTheTricksPageWhileTheMenuIsOpenAndOpensOnCare()
    {
        _menu.Open();
        Assert.Equal(InteractivesPage.Care, _navigation.InteractivesPage);
        _navigation.Show(InteractivesPage.Tricks);
        _navigation.Show(MenuTab.Shop);
        _navigation.Show(MenuTab.Interactives);
        Assert.Equal(InteractivesPage.Tricks, _navigation.InteractivesPage);

        _menu.Close();
        _menu.Open();

        Assert.Equal(InteractivesPage.Care, _navigation.InteractivesPage);
    }

    [Fact]
    public void KeepsTheLastOptionsPageForWhenOptionsIsPickedAgain()
    {
        _menu.Open();
        _navigation.Show(MenuTab.Options);
        _navigation.Show(OptionsPage.Behaviour);
        _menu.Close();

        _menu.Open();
        _navigation.Show(MenuTab.Options);

        Assert.Equal(OptionsPage.Behaviour, _navigation.OptionsPage);
    }

    [Fact]
    public void TellsOnlyAboutRealChanges()
    {
        int changes = 0;
        _navigation.Changed += () => changes++;

        _navigation.Show(MenuTab.Interactives);
        _navigation.Show(OptionsPage.Sound);
        Assert.Equal(0, changes);

        _navigation.Show(MenuTab.Options);
        _navigation.Show(OptionsPage.Behaviour);
        _navigation.Show(OptionsPage.Behaviour);
        Assert.Equal(2, changes);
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
