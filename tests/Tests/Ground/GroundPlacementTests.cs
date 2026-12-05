using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Tests.Ground;

public class GroundPlacementTests
{
    private static readonly DogWindowDimensions Window = new(192, 192);
    private const int PawsBottom = 186;

    [Fact]
    public void PawsTouchTheTopOfTheTaskbar()
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 1920, 1032);

        int top = GroundPlacement.TopTouchingGround(workArea, Window);

        Assert.Equal(1032 - PawsBottom, top);
    }

    [Theory]
    [InlineData(192, 186)]
    [InlineData(288, 279)]
    [InlineData(384, 372)]
    public void PawsTouchTheGroundAtAnyDisplayScaling(int windowSize, int pawsBottom)
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 3840, 2000);

        int top = GroundPlacement.TopTouchingGround(workArea, new DogWindowDimensions(windowSize, windowSize));

        Assert.Equal(2000 - pawsBottom, top);
    }

    [Fact]
    public void StandsOnTheBottomOfTheScreenWhenTheTaskbarIsAtTheTop()
    {
        SpaceWithoutTaskbar workArea = new(0, 48, 1920, 1032);

        int top = GroundPlacement.TopTouchingGround(workArea, Window);

        Assert.Equal(1080 - PawsBottom, top);
    }

    [Fact]
    public void UsesTheRowItIsGiven()
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 1920, 1032);

        int top = GroundPlacement.TopTouchingGround(workArea, Window, bottomRow: 95);

        Assert.Equal(1032 - 190, top);
    }

    [Fact]
    public void CanBeDraggedAnywhereAboveTheGround()
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 1920, 1032);
        Coordinates inTheAir = new(500, 300);

        Coordinates allowed = GroundPlacement.KeepAboveGround(inTheAir, workArea, Window, SpriteFacts.StandingBottomRow);

        Assert.Equal(inTheAir, allowed);
    }

    [Fact]
    public void CanBeDraggedOntoTheGround()
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 1920, 1032);
        Coordinates onTheGround = new(500, 1032 - PawsBottom);

        Coordinates allowed = GroundPlacement.KeepAboveGround(onTheGround, workArea, Window, SpriteFacts.StandingBottomRow);

        Assert.Equal(onTheGround, allowed);
    }

    [Fact]
    public void CannotBeDraggedOntoTheTaskbar()
    {
        SpaceWithoutTaskbar workArea = new(0, 0, 1920, 1032);
        Coordinates onTheTaskbar = new(500, 1032 - PawsBottom + 30);

        Coordinates allowed = GroundPlacement.KeepAboveGround(onTheTaskbar, workArea, Window, SpriteFacts.StandingBottomRow);

        Assert.Equal(new Coordinates(500, 1032 - PawsBottom), allowed);
    }

    [Fact]
    public void CannotBeDraggedPastTheBottomOfTheScreenWhenTheTaskbarIsAtTheTop()
    {
        SpaceWithoutTaskbar workArea = new(0, 48, 1920, 1032);
        Coordinates belowTheScreen = new(500, 1000);

        Coordinates allowed = GroundPlacement.KeepAboveGround(belowTheScreen, workArea, Window, SpriteFacts.StandingBottomRow);

        Assert.Equal(new Coordinates(500, 1080 - PawsBottom), allowed);
    }
}
