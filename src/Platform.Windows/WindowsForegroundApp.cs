using Core.Ground;
using Core.Hiding;
using Core.Interfaces;

namespace Platform.Windows;

public class WindowsForegroundApp : IForegroundApp
{
    private static readonly string[] DesktopClasses = ["Progman", "WorkerW"];

    public IReadOnlyList<MonitorBounds> FullscreenMonitors
    {
        get
        {
            if (!OperatingSystem.IsWindows())
            {
                return [];
            }

            return FullscreenFinder.Find(Monitors(), WindowsFrontToBack());
        }
    }

    private static List<MonitorBounds> Monitors()
    {
        List<MonitorBounds> monitors = [];
        _ = NativeMethods.EnumDisplayMonitors(0, 0, (nint _, nint _, ref NativeRect bounds, nint _) =>
        {
            monitors.Add(new MonitorBounds(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom));
            return true;
        }, 0);
        return monitors;
    }

    private static List<ScreenWindow> WindowsFrontToBack()
    {
        uint ownProcess = (uint)Environment.ProcessId;
        List<ScreenWindow> windows = [];
        _ = NativeMethods.EnumWindows((window, _) =>
        {
            int extended = NativeMethods.GetWindowLong(window, NativeMethods.GwlExStyle);
            if (CanBeSeen(window, extended, ownProcess) && NativeMethods.GetWindowRect(window, out NativeRect rect))
            {
                bool topmost = (extended & NativeMethods.WsExTopmost) != 0;
                windows.Add(new ScreenWindow(rect.Left, rect.Top, rect.Right, rect.Bottom, topmost, NativeMethods.IsZoomed(window)));
            }

            return true;
        }, 0);
        return windows;
    }

    private static bool CanBeSeen(nint window, int extended, uint ownProcess)
    {
        _ = NativeMethods.GetWindowThreadProcessId(window, out uint process);
        return process != ownProcess
            && (extended & (NativeMethods.WsExToolWindow | NativeMethods.WsExTransparent)) == 0
            && NativeMethods.IsWindowVisible(window)
            && !NativeMethods.IsIconic(window)
            && !IsCloaked(window)
            && !IsDesktop(window);
    }

    private static bool IsCloaked(nint window)
    {
        return NativeMethods.DwmGetWindowAttribute(window, NativeMethods.DwmwaCloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0;
    }

    private static bool IsDesktop(nint window)
    {
        char[] name = new char[16];
        int length = NativeMethods.GetClassName(window, name, name.Length);
        return DesktopClasses.Contains(new string(name, 0, length));
    }
}
