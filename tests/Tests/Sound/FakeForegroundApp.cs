using Core.Ground;
using Core.Interfaces;

namespace Tests.Sound;

public class FakeForegroundApp : IForegroundApp
{
    public static readonly MonitorBounds MainMonitor = new(0, 0, 1920, 1080);

    private MonitorBounds? _fullscreenMonitor;

    public int Asked { get; private set; }

    public MonitorBounds? FullscreenMonitor
    {
        get
        {
            Asked++;
            return _fullscreenMonitor;
        }
        set => _fullscreenMonitor = value;
    }
}
