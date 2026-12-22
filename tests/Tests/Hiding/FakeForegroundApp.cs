using Core.Ground;
using Core.Hiding;
using Core.Interfaces;

namespace Tests.Hiding;

public class FakeForegroundApp : IForegroundApp
{
    public static readonly MonitorBounds MainMonitor = new(0, 0, 1920, 1080);
    public static readonly MonitorBounds LeftMonitor = new(-1920, 0, 0, 1080);

    private IReadOnlyList<ScreenWindow> _windows = [];

    public int Asked { get; private set; }

    public int SoundAsked { get; private set; }

    public IReadOnlyList<MonitorBounds> Monitors { get; set; } = [MainMonitor, LeftMonitor];

    public IReadOnlyList<ScreenWindow> WindowsFrontToBack
    {
        get
        {
            Asked++;
            return _windows;
        }
        set => _windows = value;
    }

    public HashSet<int> PlayingSound { get; set; } = [];

    public bool IsPlayingSound(int processId)
    {
        SoundAsked++;
        return PlayingSound.Contains(processId);
    }

    public void PlayFullscreen(params MonitorBounds[] monitors)
    {
        _windows = [.. monitors.Select((monitor, index) => new ScreenWindow(monitor.Left, monitor.Top, monitor.Right, monitor.Bottom, IsTopmost: false, IsMaximized: false, ProcessId: 100 + index))];
        PlayingSound = [.. _windows.Select(window => window.ProcessId)];
    }
}
