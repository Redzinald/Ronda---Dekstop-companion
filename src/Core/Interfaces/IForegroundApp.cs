using Core.Ground;

namespace Core.Interfaces;

public interface IForegroundApp
{
    IReadOnlyList<MonitorBounds> FullscreenMonitors { get; }
}
