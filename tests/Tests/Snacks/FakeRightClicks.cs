using Core.Interfaces;

namespace Tests.Snacks;

public class FakeRightClicks : IRightClicks
{
    private Action? _pressed;

    public bool AreCaught => _pressed is not null;

    public void KeepForHim(Action pressed)
    {
        _pressed = pressed;
    }

    public void LetThrough()
    {
        _pressed = null;
    }

    public void Press()
    {
        _pressed?.Invoke();
    }
}
