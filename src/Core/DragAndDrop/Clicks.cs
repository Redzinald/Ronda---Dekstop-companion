using Core.Settings;

namespace Core.DragAndDrop;

public class Clicks(TimeProvider time, RondaSettings settings)
{
    private long? _firstAt;
    private bool _isPressed;
    private bool _isSecond;

    public event Action? Single;

    public event Action? Double;

    public bool WaitsForASecond { get; set; }

    private bool IsStillInTime => _firstAt is { } first && time.GetElapsedTime(first) <= settings.DoubleClickWithin;

    public void Press()
    {
        _isPressed = true;
        _isSecond = IsStillInTime;
    }

    public void Release(bool isClick)
    {
        _isPressed = false;
        if (!isClick)
        {
            return;
        }

        if (_isSecond && WaitsForASecond)
        {
            Forget();
            Double?.Invoke();
        }
        else if (WaitsForASecond)
        {
            _firstAt = time.GetTimestamp();
        }
        else
        {
            Forget();
            Single?.Invoke();
        }
    }

    public void Forget()
    {
        _firstAt = null;
        _isSecond = false;
    }

    public void Tick()
    {
        if (_firstAt is not null && !_isPressed && !IsStillInTime)
        {
            Forget();
            Single?.Invoke();
        }
    }
}
