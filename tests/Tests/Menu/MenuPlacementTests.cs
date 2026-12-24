using Core.Ground;
using Core.Menu;
using Core.Pet;

using Tests.Ground;

namespace Tests.Menu;

public class MenuPlacementTests
{
    private static readonly SpaceWithoutTaskbar FullHd = FullHdMonitor.WorkArea;

    private static DogWindowDimensions Pet(double scaling)
    {
        int size = (int)Math.Round(192 * scaling);
        return new DogWindowDimensions(size, size);
    }

    private static double CardLeft(MenuSpot spot) => spot.WindowPosition.X + (MenuLayout.WindowMargin * spot.Scaling);

    private static double CardTop(MenuSpot spot) => spot.WindowPosition.Y + (MenuLayout.WindowMargin * spot.Scaling);

    private static double CardRight(MenuSpot spot) => CardLeft(spot) + (MenuLayout.CardWidth * spot.Scaling);

    private static double CardBottom(MenuSpot spot) => CardTop(spot) + (MenuLayout.CardHeight * spot.Scaling);

    [Fact]
    public void SitsOnHisLeftWithItsBottom42PxAboveHisBox()
    {
        MenuSpot spot = MenuPlacement.Place(new Coordinates(1500, 848), Pet(1), FullHd, 1);

        Assert.Equal(MenuSide.LeftOfPet, spot.Side);
        Assert.Equal(new Coordinates(1500 - 26 - 428 - 56, 848 + 192 - 42 - 634 - 56), spot.WindowPosition);
        Assert.Equal(MenuLayout.TailTipY, spot.TailTipY);
        Assert.Equal(1500 - 26 + 25, spot.WindowPosition.X + 56 + spot.TailTipX);
    }

    [Theory]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void KeepsTheSameGapsWithWindowsScaling(double scaling)
    {
        DogWindowDimensions pet = Pet(scaling);
        Coordinates position = new(1500, 1032 - pet.Height);

        MenuSpot spot = MenuPlacement.Place(position, pet, FullHd, scaling);

        Assert.Equal(MenuSide.LeftOfPet, spot.Side);
        Assert.Equal(position.X - (26 * scaling), CardRight(spot), 0.5);
        Assert.Equal(1032 - (42 * scaling), CardBottom(spot), 0.5);
        Assert.Equal(MenuLayout.TailTipY, spot.TailTipY);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void GoesOnHisRightWhenThereIsNoRoomOnTheLeft(double scaling)
    {
        DogWindowDimensions pet = Pet(scaling);
        Coordinates position = new(300, 1032 - pet.Height);

        MenuSpot spot = MenuPlacement.Place(position, pet, FullHd, scaling);

        Assert.Equal(MenuSide.RightOfPet, spot.Side);
        Assert.Equal(position.X + pet.Width + (26 * scaling), CardLeft(spot), 0.5);
        Assert.Equal(-25, spot.TailTipX);
    }

    [Fact]
    public void WorksOnAScreenLeftOfTheMainOne()
    {
        SpaceWithoutTaskbar leftScreen = new(-1920, 0, 1920, 1032);

        MenuSpot nearLeftEdge = MenuPlacement.Place(new Coordinates(-1900, 840), Pet(1), leftScreen, 1);
        MenuSpot nearRightEdge = MenuPlacement.Place(new Coordinates(-200, 840), Pet(1), leftScreen, 1);

        Assert.Equal(MenuSide.RightOfPet, nearLeftEdge.Side);
        Assert.Equal(MenuSide.LeftOfPet, nearRightEdge.Side);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void StaysInsideTheWorkAreaWithTheTailAtHisHead(double scaling)
    {
        SpaceWithoutTaskbar shortScreen = new(0, 0, 1920, (int)Math.Round(650 * scaling));
        DogWindowDimensions pet = Pet(scaling);
        Coordinates position = new(1500, shortScreen.Bottom - pet.Height);

        MenuSpot spot = MenuPlacement.Place(position, pet, shortScreen, scaling);

        Assert.Equal(0, CardTop(spot), 0.5);
        double head = shortScreen.Bottom - (126 * scaling);
        Assert.True(head - CardTop(spot) < MenuLayout.TailTipY * scaling);
        Assert.Equal(head, CardTop(spot) + (spot.TailTipY * scaling), 1.0);
    }

    [Fact]
    public void KeepsTheTailOnTheStraightEdgeOfTheCard()
    {
        Coordinates highUp = new(1500, -200);

        MenuSpot spot = MenuPlacement.Place(highUp, Pet(1), FullHd, 1);

        Assert.Equal(0, CardTop(spot));
        Assert.Equal(MenuLayout.TailTipMinY, spot.TailTipY);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(354)]
    [InlineData(600)]
    public void IsNeverCutOffOnANarrowScreen(int petX)
    {
        SpaceWithoutTaskbar narrow = new(0, 0, 900, 1032);

        MenuSpot spot = MenuPlacement.Place(new Coordinates(petX, 840), Pet(1), narrow, 1);

        Assert.InRange(CardLeft(spot), 0, 900 - 428);
    }
}
