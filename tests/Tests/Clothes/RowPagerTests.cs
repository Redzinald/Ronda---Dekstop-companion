using Core.Clothes;
using Core.Settings;

using Tests.Menu.Scene;

namespace Tests.Clothes;

public class RowPagerTests
{
    private readonly FakeSystemAnimations _animations = new();
    private readonly RowPager _pager;

    public RowPagerTests()
    {
        _pager = new RowPager(_animations, new RondaSettings());
        _pager.Show(ClothesRow.For(ClothesPart.Body, 7));
    }

    [Fact]
    public void KeepsItsPlaceInAShorterRowUnlessThatIsPastTheEnd()
    {
        _pager.ShowMore();

        _pager.KeepPlaceIn(ClothesRow.For(ClothesPart.Body, 6));
        Assert.Equal(Math.Min(348, _pager.Row.MaxShift), _pager.Shift);

        _pager.KeepPlaceIn(ClothesRow.For(ClothesPart.Body, 3));
        Assert.Equal(0, _pager.Shift);
    }

    [Fact]
    public void PagesToTheEndAndBack()
    {
        Assert.False(_pager.CanShowEarlier);

        _pager.ShowMore();
        Assert.Equal(348, _pager.Shift);
        Assert.True(_pager.CanShowMore);

        _pager.ShowMore();
        Assert.Equal(_pager.Row.MaxShift, _pager.Shift);
        Assert.False(_pager.CanShowMore);

        _pager.ShowEarlier();
        _pager.ShowEarlier();
        Assert.Equal(0, _pager.Shift);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(6)]
    public void OpensWithTheAskedPieceInView(int index)
    {
        _pager.Show(ClothesRow.For(ClothesPart.Body, 7), withInView: index);

        Assert.True(_pager.IsInView(index));
        Assert.InRange(_pager.Shift, 0, _pager.Row.MaxShift);
    }

    [Fact]
    public void DoesNotSlideWithWindowsAnimationsOff()
    {
        Assert.Equal(TimeSpan.FromSeconds(0.25), _pager.SlideTime);

        _animations.AreOn = false;

        Assert.Equal(TimeSpan.Zero, _pager.SlideTime);
    }
}
