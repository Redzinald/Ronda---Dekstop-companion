using Core.Interfaces;

namespace Tests.Settings;

public class FakeAutostart : IAutostart
{
    public bool? IsOn { get; private set; }

    public void TurnOn()
    {
        IsOn = true;
    }

    public void TurnOff()
    {
        IsOn = false;
    }
}
