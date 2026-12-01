using Core.Pet;

namespace Core.Ground;

public static class GroundPlacement
{
    private const int FrameSize = 96;
    private const int PawsBottomRow = 93;

    public static Coordinates StartPosition(SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        int pawsBottom = (int)Math.Round(window.Height * PawsBottomRow / (double)FrameSize);
        return new Coordinates(workArea.Right - window.Width, workArea.Bottom - pawsBottom);
    }
}
