using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Core.Wander;

public static class JumpTakeOff
{
    public static double RoomToEdge(int dogX, Facing facing, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        double paw = facing.InFrame(SpriteFacts.JumpLeadingPawX);
        double pawX = dogX + (paw * window.Scale);
        double room = facing == Facing.Left ? pawX - workArea.X : workArea.Right - pawX;
        return room / window.Scale;
    }
}
