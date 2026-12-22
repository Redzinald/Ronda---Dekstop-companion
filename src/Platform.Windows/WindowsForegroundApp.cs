using System.Runtime.InteropServices;

using Core.Interfaces;

namespace Platform.Windows;

public class WindowsForegroundApp : IForegroundApp
{
    private static readonly string[] DesktopClasses = ["Progman", "WorkerW"];

    public bool IsFullscreen => OperatingSystem.IsWindows() && (ShellSaysFullscreen() || ForegroundCoversItsMonitor());

    private static bool ShellSaysFullscreen()
    {
        return NativeMethods.SHQueryUserNotificationState(out int state) == 0
            && state is NativeMethods.QunsBusy or NativeMethods.QunsRunningD3dFullScreen or NativeMethods.QunsPresentationMode;
    }

    private static bool ForegroundCoversItsMonitor()
    {
        nint window = NativeMethods.GetForegroundWindow();
        if (window == 0 || window == NativeMethods.GetShellWindow() || window == NativeMethods.GetDesktopWindow() || IsDesktop(window) || NativeMethods.IsZoomed(window))
        {
            return false;
        }

        nint monitor = NativeMethods.MonitorFromWindow(window, NativeMethods.MonitorDefaultToNull);
        NativeMonitorInfo info = new() { Size = Marshal.SizeOf<NativeMonitorInfo>() };
        return monitor != 0
            && NativeMethods.GetWindowRect(window, out NativeRect rect)
            && NativeMethods.GetMonitorInfo(monitor, ref info)
            && rect.Left <= info.Monitor.Left
            && rect.Top <= info.Monitor.Top
            && rect.Right >= info.Monitor.Right
            && rect.Bottom >= info.Monitor.Bottom;
    }

    private static bool IsDesktop(nint window)
    {
        char[] name = new char[16];
        int length = NativeMethods.GetClassName(window, name, name.Length);
        return DesktopClasses.Contains(new string(name, 0, length));
    }
}
