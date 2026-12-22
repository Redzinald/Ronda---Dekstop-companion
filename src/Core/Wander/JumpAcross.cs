using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace Core.Wander;

public class JumpAcross(ClipCatalog clips)
{
    private SpaceWithoutTaskbar _from = new(0, 0, 0, 0);
    private int _startY;
    private int _floorChange;

    public SpaceWithoutTaskbar? Onto { get; private set; }

    public double Stretch { get; private set; } = 1;

    public void Aim(SpaceWithoutTaskbar from, SpaceWithoutTaskbar? onto)
    {
        _from = from;
        Onto = onto;
        Stretch = 1;
    }

    public void Cancel()
    {
        Onto = null;
    }

    public void TakeOff(int x, int y, Facing facing, DogWindowDimensions window)
    {
        double distance = clips.DistanceOf(ClipNames.JumpForward);
        double gap = JumpTakeOff.RoomToEdge(x, facing, _from, window);
        Stretch = Math.Max(0, distance + gap) / distance;
        _startY = y;
        _floorChange = GroundPlacement.TopTouchingGround(Onto ?? _from, window) - y;
    }

    public int YAt(int frame)
    {
        int changesDone = Math.Clamp(frame - SpriteFacts.JumpFloorChangeFirstFrame, 0, SpriteFacts.JumpFloorChangeFrames);
        return _startY + (int)Math.Round(_floorChange * changesDone / (double)SpriteFacts.JumpFloorChangeFrames);
    }
}
