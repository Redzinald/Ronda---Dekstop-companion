using Core.Menu;
using Core.Tricks;

namespace Tests.Tricks;

public class TrickPagerTests
{
    private readonly MenuNavigation _navigation;
    private readonly TrickPager _pager;

    public TrickPagerTests()
    {
        _navigation = new MenuNavigation(new TrickScene().Menu);
        _pager = new TrickPager(_navigation);
    }

    [Fact]
    public void OpensAtTheTop()
    {
        Assert.Equal([Trick.GivePaw, Trick.Spin, Trick.RollOver], _pager.Shown);
        Assert.False(_pager.CanShowEarlier);
        Assert.True(_pager.CanShowMore);
    }

    [Fact]
    public void ShowsOnlyNewTricksOnTheNextPage()
    {
        _pager.ShowMore();
        Assert.Equal([Trick.HighFive, Trick.Backflip, Trick.Kiss], _pager.Shown);
        Assert.True(_pager.CanShowEarlier);

        _pager.ShowEarlier();
        Assert.Equal([Trick.GivePaw, Trick.Spin, Trick.RollOver], _pager.Shown);
    }

    [Fact]
    public void ShowsEveryTrickOnce()
    {
        List<Trick> seen = [.. _pager.Shown];
        while (_pager.CanShowMore)
        {
            _pager.ShowMore();
            seen.AddRange(_pager.Shown);
        }

        Assert.Equal(Enum.GetValues<Trick>(), seen);
    }

    [Fact]
    public void StopsAtBothEnds()
    {
        int changes = 0;
        _pager.Changed += () => changes++;

        _pager.ShowEarlier();
        Assert.Equal(0, changes);

        while (_pager.CanShowMore)
        {
            _pager.ShowMore();
        }

        int changesAtTheEnd = changes;
        _pager.ShowMore();
        Assert.Equal(changesAtTheEnd, changes);
        Assert.Contains(Enum.GetValues<Trick>()[^1], _pager.Shown);
    }

    [Fact]
    public void GoesBackToTheTopWhenThePageOpensAgain()
    {
        _navigation.Show(MenuTab.Tricks);
        _pager.ShowMore();

        _navigation.Show(MenuTab.Care);
        _navigation.Show(MenuTab.Tricks);

        Assert.Equal(Trick.GivePaw, _pager.Shown[0]);
    }
}
