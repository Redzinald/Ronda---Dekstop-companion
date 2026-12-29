using Core.Pet;
using Core.Settings;

namespace Core.Ground;

public class Fall(TimeProvider time, RondaSettings settings)
{
    private Coordinates? _droppedAt;
    private long _startedAt;
    private double _sidewaysSpeed;
    private double _downSpeed;

    public bool IsFalling => _droppedAt is not null;

    public void Start(Coordinates droppedAt, double sidewaysSpeed = 0, double downSpeed = 0)
    {
        _droppedAt = droppedAt;
        _sidewaysSpeed = sidewaysSpeed;
        _downSpeed = downSpeed;
        _startedAt = time.GetTimestamp();
    }

    public void Stop()
    {
        _droppedAt = null;
    }

    public Coordinates Update(SpaceWithoutTaskbar workArea, DogWindowDimensions window, int bottomRow)
    {
        Coordinates droppedAt = _droppedAt!;

        double seconds = time.GetElapsedTime(_startedAt).TotalSeconds;
        double gravity = settings.Gravity * window.Scale;

        int ground = GroundPlacement.TopTouchingGround(workArea, window, bottomRow);
        double fallen = (_downSpeed * window.Scale * seconds) + (0.5 * gravity * seconds * seconds);
        int highest = Math.Min(droppedAt.Y, workArea.Y);
        int y = (int)Math.Round(Math.Min(Math.Max(droppedAt.Y + fallen, highest), ground));
        if (y == ground)
        {
            _droppedAt = null;
        }

        return new Coordinates(XAfter(seconds, droppedAt.X, workArea, window), y);
    }

    private int XAfter(double seconds, int from, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        double moved = _sidewaysSpeed * window.Scale * (1 - Math.Exp(-seconds * settings.FallSidewaysDrag)) / settings.FallSidewaysDrag;
        int leftmost = Math.Min(from, workArea.X);
        int rightmost = Math.Max(from, workArea.Right - window.Width);
        return (int)Math.Round(Math.Clamp(from + moved, leftmost, rightmost));
    }
}
