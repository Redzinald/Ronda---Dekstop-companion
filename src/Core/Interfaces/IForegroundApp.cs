using Core.Ground;

namespace Core.Interfaces;

public interface IForegroundApp
{
    MonitorBounds? FullscreenMonitor { get; }
}
