using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Snacks;

public class Biscuit(IMouseCursor cursor, TimeProvider time, RondaSettings settings)
{
    private Coordinates _center = new(0, 0);
    private Coordinates? _pressedAt;
    private Coordinates? _slidesTo;
    private long _slidesSince;
    private TimeSpan _slidesFor;
    private long _outSince;

    public event Action? Changed;

    public event Action? Clicked;

    public bool IsOut { get; private set; }

    public bool IsInYourHand => IsOut && _slidesTo is null;

    public TimeSpan OutFor => IsOut ? time.GetElapsedTime(_outSince) : TimeSpan.Zero;

    public void TakeOut()
    {
        _pressedAt = null;
        _slidesTo = null;
        _outSince = time.GetTimestamp();
        IsOut = true;
        Changed?.Invoke();
    }

    public void PutAway()
    {
        if (IsOut)
        {
            _pressedAt = null;
            _slidesTo = null;
            IsOut = false;
            Changed?.Invoke();
        }
    }

    public void SlideTo(Coordinates target, TimeSpan duration)
    {
        _center = Follow();
        _slidesTo = target;
        _slidesSince = time.GetTimestamp();
        _slidesFor = duration;
    }

    public Coordinates Follow()
    {
        if (_slidesTo is { } target)
        {
            double share = Math.Clamp(time.GetElapsedTime(_slidesSince) / _slidesFor, 0, 1);
            return _center + ((target - _center) * share);
        }

        _center = cursor.GetPosition() ?? _center;
        if (_pressedAt is { } pressedAt && IsADrag(_center - pressedAt))
        {
            _pressedAt = null;
        }

        return _center;
    }

    public void Press()
    {
        if (IsInYourHand)
        {
            _pressedAt = Follow();
        }
    }

    public void Release()
    {
        if (!IsInYourHand)
        {
            return;
        }

        _ = Follow();
        bool isClick = _pressedAt is not null;
        _pressedAt = null;
        if (isClick)
        {
            Clicked?.Invoke();
        }
    }

    private bool IsADrag(Coordinates moved)
    {
        return double.Hypot(moved.X, moved.Y) >= settings.SnackClickMovesUnder;
    }
}
