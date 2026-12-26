using Core.Ground;

namespace Core.Hiding;

public record ScreenWindow(int Left, int Top, int Right, int Bottom, bool IsTopmost, bool IsMaximized, int ProcessId, bool HasFrame = true)
{
    public bool Covers(MonitorBounds monitor) => Left <= monitor.Left && Top <= monitor.Top && Right >= monitor.Right && Bottom >= monitor.Bottom;

    public bool Overlaps(MonitorBounds monitor) => Left < monitor.Right && Right > monitor.Left && Top < monitor.Bottom && Bottom > monitor.Top;
}
