using Core.Settings;

namespace Core.Pet;

public class Turning(RondaSettings settings)
{
    private int _cursorMarker; // Furthest cursor X reached in the direction he faces

    public Facing Facing { get; private set; } = Facing.Left;

    public void Face(Facing facing)
    {
        Facing = facing;
    }

    public void StartFrom(int cursorX)
    {
        _cursorMarker = cursorX;
    }

    public void Follow(int cursorX, DogWindowDimensions window)
    {
        int threshold = window.ToScreen(settings.PixelDiffOnDragTurn);
        if (Facing == Facing.Right)
        {
            _cursorMarker = Math.Max(_cursorMarker, cursorX);
            if (cursorX <= _cursorMarker - threshold)
            {
                Facing = Facing.Left;
                _cursorMarker = cursorX;
            }
        }
        else
        {
            _cursorMarker = Math.Min(_cursorMarker, cursorX);
            if (cursorX >= _cursorMarker + threshold)
            {
                Facing = Facing.Right;
                _cursorMarker = cursorX;
            }
        }
    }
}
