using Core.Ground;
using Core.Pet;

namespace Tests.Ground;

public class GroundPlacementTests
{
    // 96 px frame at 2x on a 100% display. The paws' bottom edge (sprite row 93) is 186 px from the window top.
    private static readonly DogWindowDimensions Window = new(192, 192);
    private const int PawsBottom = 186;

    [Fact]
    public void PawsTouchTheTopOfTheTaskbar()
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 1920, 1032); // 1920x1080 with a 48 px taskbar at the bottom

        Coordinates position = GroundPlacement.StartPosition(workArea, Window);

        Assert.Equal(1032 - PawsBottom, position.Y);
    }

    [Fact]
    public void StandsAgainstTheRightEdge()
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 1920, 1032);

        Coordinates position = GroundPlacement.StartPosition(workArea, Window);

        Assert.Equal(1920 - 192, position.X);
    }

    [Theory]
    [InlineData(192, 186)] // 100%
    [InlineData(288, 279)] // 150%
    [InlineData(384, 372)] // 200%
    public void PawsTouchTheGroundAtAnyDisplayScaling(int windowSize, int pawsBottom)
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 3840, 2000);

        Coordinates position = GroundPlacement.StartPosition(workArea, new DogWindowDimensions(windowSize, windowSize));

        Assert.Equal(2000 - pawsBottom, position.Y);
    }

    [Fact]
    public void StandsOnTheBottomOfTheScreenWhenTheTaskbarIsAtTheTop()
    {
        SpaceWithoutTaskbar workArea = new(0, 48, 1920, 1032); // the taskbar takes the top 48 px

        Coordinates position = GroundPlacement.StartPosition(workArea, Window);

        Assert.Equal(1080 - PawsBottom, position.Y);
    }

    [Fact]
    public void StandsLeftOfATaskbarOnTheRight()
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 1872, 1080); // the taskbar takes the right 48 px

        Coordinates position = GroundPlacement.StartPosition(workArea, Window);

        Assert.Equal(new Coordinates(1872 - 192, 1080 - PawsBottom), position);
    }

    [Fact]
    public void WorksOnAMonitorLeftOfTheMainOne()
    {
        SpaceWithoutTaskbar workArea = new(-1920, 0, 1920, 1032); // monitors left of the main one have negative X

        Coordinates position = GroundPlacement.StartPosition(workArea, Window);

        Assert.Equal(new Coordinates(-192, 1032 - PawsBottom), position);
    }
}
