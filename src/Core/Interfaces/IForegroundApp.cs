using Core.Ground;
using Core.Hiding;

namespace Core.Interfaces;

public interface IForegroundApp
{
    IReadOnlyList<MonitorBounds> Monitors { get; }

    IReadOnlyList<ScreenWindow> WindowsFrontToBack { get; }

    bool IsPlayingSound(int processId);
}
