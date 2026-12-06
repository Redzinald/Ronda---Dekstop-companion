using Core.Pet;
using Core.Settings;

namespace Core.Ground;

public class Fall(TimeProvider time, RondaSettings settings)
{
    private Coordinates? _droppedAt;
    private long _startedAt;

    public bool IsFalling => _droppedAt is not null;

    public void Start(Coordinates droppedAt)
    {
        _droppedAt = droppedAt;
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
        int y = (int)Math.Round(Math.Min(droppedAt.Y + (0.5 * gravity * seconds * seconds), ground));
        if (y == ground)
        {
            _droppedAt = null;
        }

        return droppedAt with { Y = y };
    }
}
