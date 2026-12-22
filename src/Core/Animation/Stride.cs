using Core.Pet;

namespace Core.Animation;

public class Stride(ClipCatalog clips)
{
    private int _startX;
    private double _moveWhenFrameEnds;

    public Facing Direction { get; private set; }

    public double Moved { get; private set; }

    public double MovedWhenFrameEnds => Moved + _moveWhenFrameEnds;

    public void Begin(int startX, Facing direction)
    {
        _startX = startX;
        Direction = direction;
        Moved = 0;
        _moveWhenFrameEnds = 0;
    }

    public void Step(string clip, int frame, double stretch = 1)
    {
        Moved += _moveWhenFrameEnds;
        _moveWhenFrameEnds = clips.MoveOf(clip, frame) * stretch;
    }

    public int XAfter(double moved, DogWindowDimensions window)
    {
        int distance = window.ToScreen(moved);
        return Direction == Facing.Left ? _startX - distance : _startX + distance;
    }
}