using Core.Interfaces;

namespace Tests.Tricks;

public class FakeEscapeKey : IEscapeKey
{
    private bool _wasPressed;

    public void Press()
    {
        _wasPressed = true;
    }

    public bool WasPressed()
    {
        bool pressed = _wasPressed;
        _wasPressed = false;
        return pressed;
    }
}
