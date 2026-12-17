using Core.Menu;
using Core.Pet;

namespace Tests.Menu;

public class MenuSpotTests
{
    private static readonly Coordinates Window = new(1000, 300);

    private static MenuSpot Spot(MenuSide side = MenuSide.LeftOfPet, double scaling = 1)
    {
        return new MenuSpot(Window, scaling, side, MenuLayout.TailTipY);
    }

    private static Coordinates OnCard(int x, int y, double scaling = 1)
    {
        return new Coordinates(Window.X + (int)Math.Round((56 + x) * scaling), Window.Y + (int)Math.Round((56 + y) * scaling));
    }

    [Fact]
    public void CatchesTheMouseOnTheCard()
    {
        Assert.True(Spot().CatchesMouse(OnCard(214, 317)));
        Assert.True(Spot().CatchesMouse(OnCard(0, 300)));
        Assert.True(Spot().CatchesMouse(OnCard(427, 300)));
    }

    [Fact]
    public void LetsTheMouseThroughAroundTheCard()
    {
        Assert.False(Spot().CatchesMouse(OnCard(-10, 300)));
        Assert.False(Spot().CatchesMouse(OnCard(214, -10)));
        Assert.False(Spot().CatchesMouse(OnCard(214, 650)));
    }

    [Fact]
    public void LetsTheMouseThroughOutsideTheRoundedCorners()
    {
        Assert.False(Spot().CatchesMouse(OnCard(0, 0)));
        Assert.False(Spot().CatchesMouse(OnCard(427, 633)));
        Assert.True(Spot().CatchesMouse(OnCard(10, 10)));
    }

    [Fact]
    public void CatchesTheMouseOnTheTail()
    {
        Assert.True(Spot().CatchesMouse(OnCard(440, 550)));
        Assert.False(Spot().CatchesMouse(OnCard(440, 520)));
        Assert.False(Spot().CatchesMouse(OnCard(-12, 550)));
    }

    [Fact]
    public void FindsTheTailOnTheLeftWhenTheMenuIsOnHisRight()
    {
        MenuSpot spot = Spot(MenuSide.RightOfPet);

        Assert.True(spot.CatchesMouse(OnCard(-12, 550)));
        Assert.False(spot.CatchesMouse(OnCard(440, 550)));
    }

    [Fact]
    public void FollowsWindowsScaling()
    {
        MenuSpot spot = Spot(scaling: 1.5);
        Coordinates pastTheUnscaledCard = new(Window.X + 656, Window.Y + 356);

        Assert.True(spot.CatchesMouse(OnCard(420, 300, 1.5)));
        Assert.False(spot.CatchesMouse(OnCard(-10, 300, 1.5)));
        Assert.True(spot.CatchesMouse(pastTheUnscaledCard));
        Assert.False(Spot().CatchesMouse(pastTheUnscaledCard));
    }
}
