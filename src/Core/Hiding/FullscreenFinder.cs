using Core.Ground;
using Core.Interfaces;
using Core.Settings;

namespace Core.Hiding;

public class FullscreenFinder(IForegroundApp screen, RondaSettings settings, TimeProvider time)
{
    private readonly Dictionary<int, long> _lastHeard = [];

    public IReadOnlyList<MonitorBounds> Find()
    {
        List<(MonitorBounds Monitor, ScreenWindow Window)> covered = CoveredMonitors(screen.Monitors, screen.WindowsFrontToBack);
        HashSet<int> apps = [.. covered.Select(each => each.Window.ProcessId)];
        foreach (int gone in _lastHeard.Keys.Where(app => !apps.Contains(app)).ToList())
        {
            _ = _lastHeard.Remove(gone);
        }

        foreach (int app in apps.Where(screen.IsPlayingSound))
        {
            _lastHeard[app] = time.GetTimestamp();
        }

        return [.. covered.Where(each => HeardLately(each.Window.ProcessId)).Select(each => each.Monitor)];
    }

    private bool HeardLately(int app)
    {
        return _lastHeard.TryGetValue(app, out long heard) && time.GetElapsedTime(heard) <= settings.FullscreenSilenceGrace;
    }

    private static List<(MonitorBounds Monitor, ScreenWindow Window)> CoveredMonitors(IEnumerable<MonitorBounds> monitors, IEnumerable<ScreenWindow> frontToBack)
    {
        List<MonitorBounds> undecided = [.. monitors];
        List<(MonitorBounds, ScreenWindow)> covered = [];
        foreach (ScreenWindow window in frontToBack)
        {
            foreach (MonitorBounds monitor in undecided.Where(window.Overlaps).ToList())
            {
                bool showsFullscreen = window.Covers(monitor) && !(window.IsMaximized && window.HasFrame);
                if (showsFullscreen)
                {
                    covered.Add((monitor, window));
                }

                if (showsFullscreen || !window.IsTopmost)
                {
                    _ = undecided.Remove(monitor);
                }
            }

            if (undecided.Count == 0)
            {
                break;
            }
        }

        return covered;
    }
}
