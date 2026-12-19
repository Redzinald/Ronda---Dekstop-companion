using Core.Interfaces;

namespace Tests.Sound;

public class FakeForegroundApp : IForegroundApp
{
    private bool _isFullscreen;

    public int Asked { get; private set; }

    public bool IsFullscreen
    {
        get
        {
            Asked++;
            return _isFullscreen;
        }
        set => _isFullscreen = value;
    }
}
