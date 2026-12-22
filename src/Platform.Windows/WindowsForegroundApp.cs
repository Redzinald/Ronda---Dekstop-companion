using System.Runtime.InteropServices;

using Core.Ground;
using Core.Interfaces;

namespace Platform.Windows;

public class WindowsForegroundApp : IForegroundApp
{
    private static readonly string[] DesktopClasses = ["Progman", "WorkerW"];

    public MonitorBounds? FullscreenMonitor
    {
        get
        {
            if (!OperatingSystem.IsWindows())
            {
                return null;
            }

            return MonitorCoveredBy(NativeMethods.GetForegroundWindow()) ?? (ShellSaysFullscreen() ? FirstCoveredMonitor() : null);
        }
    }

    private static bool ShellSaysFullscreen()
    {
        return NativeMethods.SHQueryUserNotificationState(out int state) == 0
            && state is NativeMethods.QunsBusy or NativeMethods.QunsRunningD3dFullScreen or NativeMethods.QunsPresentationMode;
    }

    private static MonitorBounds? FirstCoveredMonitor()
    {
        MonitorBounds? covered = null;
        _ = NativeMethods.EnumWindows((window, _) =>
        {
            covered = MonitorCoveredBy(window);
            return covered is null;
        }, 0);
        return covered;
    }

    private static MonitorBounds? MonitorCoveredBy(nint window)
    {
        if (window == 0
            || window == NativeMethods.GetShellWindow()
            || window == NativeMethods.GetDesktopWindow()
            || !NativeMethods.IsWindowVisible(window)
            || NativeMethods.IsIconic(window)
            || NativeMethods.IsZoomed(window)
            || IsCloaked(window)
            || IsDesktop(window))
        {
            return null;
        }

        nint monitor = NativeMethods.MonitorFromWindow(window, NativeMethods.MonitorDefaultToNull);
        NativeMonitorInfo info = new() { Size = Marshal.SizeOf<NativeMonitorInfo>() };
        if (monitor == 0 || !NativeMethods.GetWindowRect(window, out NativeRect rect) || !NativeMethods.GetMonitorInfo(monitor, ref info))
        {
            return null;
        }

        NativeRect bounds = info.Monitor;
        bool covers = rect.Left <= bounds.Left && rect.Top <= bounds.Top && rect.Right >= bounds.Right && rect.Bottom >= bounds.Bottom;
        return covers ? new MonitorBounds(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom) : null;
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
