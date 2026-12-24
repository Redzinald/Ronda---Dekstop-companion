using Core.Animation;

namespace Core.Pet;

public static class FacingGeometry
{
    public static int Sign(this Facing facing)
    {
        return facing == Facing.Left ? -1 : 1;
    }

    public static double InFrame(this Facing facing, double leftWhenFacingLeft, double width = 0)
    {
        return facing == Facing.Left ? leftWhenFacingLeft : SpriteFacts.FrameSize - leftWhenFacingLeft - width;
    }
}
