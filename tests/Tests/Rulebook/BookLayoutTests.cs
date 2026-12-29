using Core.Ground;
using Core.Pet;
using Core.Rulebook;

namespace Tests.Rulebook;

public class BookLayoutTests
{
    private static BookCommand? At(int bookX, int bookY, int page)
    {
        return BookLayout.CommandAt(240 + 128 + bookX, 164 + 150 + bookY, page);
    }

    [Fact]
    public void TheCornersTheXAndTheTagCanBeClicked()
    {
        Assert.Equal(BookCommand.Close, At(640, 50, 2));
        Assert.Equal(BookCommand.GoTo(0), At(350, 150, 2));
        Assert.Equal(BookCommand.Next, At(630, 400, 2));
        Assert.Equal(BookCommand.Previous, At(50, 400, 2));
    }

    [Theory]
    [InlineData(1, 38, 43)]
    [InlineData(2, 80, 81)]
    [InlineData(3, 122, 119)]
    [InlineData(4, 164, 157)]
    [InlineData(5, 206, 195)]
    [InlineData(6, 248, 233)]
    [InlineData(7, 290, 271)]
    [InlineData(8, 332, 309)]
    [InlineData(9, 374, 347)]
    public void EachTabAndEachLineOfTheListOpensItsOwnPage(int page, int tabTop, int lineTop)
    {
        foreach (int down in (int[])[0, 35])
        {
            Assert.Equal(BookCommand.GoTo(page), At(700, tabTop + down, 2));
            Assert.Equal(BookCommand.GoTo(page), At(500, lineTop + down, 0));
        }
    }

    [Fact]
    public void TheContentsHaveNoWayBackAndOtherPagesHaveNoList()
    {
        Assert.Null(At(50, 400, 0));
        Assert.Null(At(500, 43 + 76 + 5, 2));
    }

    [Theory]
    [InlineData(1, 240, -30)]
    [InlineData(1.5, -120, -305)]
    public void LiesInTheMiddleOfTheWorkArea(double scale, int x, int y)
    {
        Assert.Equal(new Coordinates(x, y), BookLayout.WindowCorner(new SpaceWithoutTaskbar(0, 0, 1920, 1040), scale));
    }

    [Theory]
    [InlineData(1, 500, 300)]
    [InlineData(1.5, 200, 50)]
    public void StaysUnderTheCursorAtTheSpotItIsHeldAlsoOnAScaledMonitor(double scale, int x, int y)
    {
        Assert.Equal(new Coordinates(x, y), BookLayout.WindowCornerWhenHeld(new Coordinates(1100, 800), 600, 500, scale));
    }
}
