using Core.Menu;

namespace Tests.Menu;

public class MenuNavigationTests
{
    private readonly MenuNavigation _navigation = new();

    [Fact]
    public void StartsOnInteractivesWithTheSoundPageReady()
    {
        Assert.Equal(MenuTab.Interactives, _navigation.Tab);
        Assert.Equal(OptionsPage.Sound, _navigation.OptionsPage);
    }

    [Fact]
    public void SwitchesBetweenTheTabs()
    {
        _navigation.Show(MenuTab.Options);
        Assert.Equal(MenuTab.Options, _navigation.Tab);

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
}
