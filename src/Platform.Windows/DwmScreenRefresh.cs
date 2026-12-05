using Core.Abstractions;

namespace Platform.Windows;

public class DwmScreenRefresh : IScreenRefresh
{
    private static readonly TimeSpan FallbackFrameTime = TimeSpan.FromMilliseconds(16);

    public void WaitForNextRefresh()
    {
        if (!OperatingSystem.IsWindows() || NativeMethods.DwmFlush() < 0)
        {
            Thread.Sleep(FallbackFrameTime);
        }
    }
}
