using Core.Ground;

namespace Core.Hiding;

public static class FullscreenFinder
{
    public static List<MonitorBounds> Find(IEnumerable<MonitorBounds> monitors, IEnumerable<ScreenWindow> frontToBack)
    {
        List<MonitorBounds> undecided = [.. monitors];
        List<MonitorBounds> fullscreen = [];
        foreach (ScreenWindow window in frontToBack)
        {
            foreach (MonitorBounds monitor in undecided.Where(window.Overlaps).ToList())
            {
                bool showsFullscreen = window.Covers(monitor) && !window.IsMaximized;
                if (showsFullscreen)
                {
                    fullscreen.Add(monitor);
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

        return fullscreen;
    }
}
