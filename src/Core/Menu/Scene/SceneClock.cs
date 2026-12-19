using Core.Interfaces;

namespace Core.Menu.Scene;

public class SceneClock
{
    private readonly TimeProvider _time;
    private long _openedAt;
    private double _stoppedAt;

    public SceneClock(PetMenu menu, ISystemAnimations animations, TimeProvider time)
    {
        _time = time;
        menu.Opened += () =>
        {
            _openedAt = time.GetTimestamp();
            _stoppedAt = 0;
            IsMoving = animations.AreOn;
            Changed?.Invoke();
        };
        menu.Closed += () =>
        {
            _stoppedAt = Seconds;
            IsMoving = false;
            Changed?.Invoke();
        };
    }

    public event Action? Changed;

    public bool IsMoving { get; private set; }

    public double Seconds => IsMoving ? _time.GetElapsedTime(_openedAt).TotalSeconds : _stoppedAt;
}
