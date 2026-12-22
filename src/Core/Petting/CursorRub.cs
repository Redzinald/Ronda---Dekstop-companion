using Core.Animation;
using Core.Pet;
using Core.Settings;

namespace Core.Petting;

public class CursorRub(TimeProvider time, RondaSettings settings)
{
    private readonly Queue<(long At, double X)> _samples = [];

    public bool Track(Coordinates cursor, Coordinates dog, DogWindowDimensions window, Facing facing)
    {
        double x = (cursor.X - dog.X) / window.Scale;
        double y = (cursor.Y - dog.Y) / window.Scale;
        double xFacingLeft = facing == Facing.Left ? x : SpriteFacts.FrameSize - x;
        if (!settings.RubArea.Contains(xFacingLeft, y))
        {
            Forget();
            return false;
        }

        long now = time.GetTimestamp();
        _samples.Enqueue((now, x));
        while (time.GetElapsedTime(_samples.Peek().At, now) > settings.RubWithin)
        {
            _samples.Dequeue();
        }

        double path = 0;
        int turns = 0;
        int direction = 0;
        double? previous = null;
        foreach ((_, double sampleX) in _samples)
        {
            if (previous is { } before)
            {
                double step = sampleX - before;
                int sign = Math.Sign(step);
                path += Math.Abs(step);
                if (sign != 0 && direction != 0 && sign != direction)
                {
                    turns++;
                }

                if (sign != 0)
                {
                    direction = sign;
                }
            }

            previous = sampleX;
        }

        return path >= settings.RubDistance && turns >= settings.RubTurns;
    }

    public void Forget()
    {
        _samples.Clear();
    }
}
