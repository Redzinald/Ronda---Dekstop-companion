using Core.Settings;

namespace Core.Animation;

public class TickSchedule(TimeProvider time, RondaSettings settings)
{
    private readonly Lock _lock = new();
    private long _startedAt = time.GetTimestamp();
    private long _ticksTaken;

    public void Restart()
    {
        lock (_lock)
        {
            _startedAt = time.GetTimestamp();
            _ticksTaken = 0;
        }
    }

    public bool TryTakeTick(out TimeSpan wait)
    {
        lock (_lock)
        {
            TimeSpan late = time.GetElapsedTime(_startedAt) - (settings.TickInterval * (_ticksTaken + 1));
            if (late < TimeSpan.Zero)
            {
                wait = -late;
                return false;
            }

            if (late >= settings.TickInterval)
            {
                _startedAt = time.GetTimestamp();
                _ticksTaken = 0;
            }
            else
            {
                _ticksTaken++;
            }

            wait = TimeSpan.Zero;
            return true;
        }
    }
}
