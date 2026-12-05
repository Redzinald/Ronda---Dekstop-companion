using Core.Animation;
using Core.Pet;

namespace Core.Ground;

public static class GroundPlacement
{
    public static Coordinates KeepAboveGround(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window, int bottomRow)
    {
        int lowest = TopTouchingGround(workArea, window, bottomRow);
        return position.Y > lowest ? position with { Y = lowest } : position;
    }

    public static int TopTouchingGround(SpaceWithoutTaskbar workArea, DogWindowDimensions window, int bottomRow = SpriteFacts.StandingBottomRow)
    {
        int feetFromTop = window.ToScreen(bottomRow);
        return workArea.Bottom - feetFromTop;
    }
}
