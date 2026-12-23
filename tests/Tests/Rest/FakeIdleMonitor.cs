using Core.Interfaces;

namespace Tests.Rest;

public class FakeIdleMonitor(TimeProvider time) : IIdleMonitor
{
    private long _lastInput = time.GetTimestamp();

    public TimeSpan IdleFor => time.GetElapsedTime(_lastInput);

    public void Input()
    {
        _lastInput = time.GetTimestamp();
    }
}
