using Core.Ground;
using Core.Interfaces;

namespace Tests.Sound;

public class FakeForegroundApp : IForegroundApp
{
    public static readonly MonitorBounds MainMonitor = new(0, 0, 1920, 1080);

    private IReadOnlyList<MonitorBounds> _fullscreenMonitors = [];

    public int Asked { get; private set; }

    public IReadOnlyList<MonitorBounds> FullscreenMonitors
    {
        get
        {
            Asked++;
            return _fullscreenMonitors;
        }
        set => _fullscreenMonitors = value;
    }
}
