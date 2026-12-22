using Core.Pet;
using Core.Settings;

namespace Core.Play;

public class Fling(TimeProvider time, RondaSettings settings)
{
    private readonly Queue<(long At, Coordinates Position)> _recent = new();

    public void Start(Coordinates position)
    {
        _recent.Clear();
        Add(position);
    }

    public void Add(Coordinates position)
    {
        long now = time.GetTimestamp();
        _recent.Enqueue((now, position));
        while (time.GetElapsedTime(_recent.Peek().At, now) > settings.BallFlingMeasuredOver)
        {
            _ = _recent.Dequeue();
        }
    }

    public (double X, double Y) SpeedPerSecond()
    {
        if (_recent.Count < 2)
        {
            return (0, 0);
        }

        (long firstAt, Coordinates first) = _recent.Peek();
        (long lastAt, Coordinates last) = _recent.Last();
        double seconds = time.GetElapsedTime(firstAt, lastAt).TotalSeconds;
        return seconds > 0 ? ((last.X - first.X) / seconds, (last.Y - first.Y) / seconds) : (0, 0);
    }
}
