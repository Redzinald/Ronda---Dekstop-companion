namespace Platform.Windows;

internal static class WindowFacts
{
    private static readonly string[] DesktopClasses = ["Progman", "WorkerW"];

    internal static uint ProcessOf(nint window)
    {
        _ = NativeMethods.GetWindowThreadProcessId(window, out uint process);
        return process;
    }

    internal static bool CanBeSeen(nint window, int extended, string className)
    {
        return (extended & (NativeMethods.WsExToolWindow | NativeMethods.WsExTransparent)) == 0
            && NativeMethods.IsWindowVisible(window)
            && !NativeMethods.IsIconic(window)
            && !IsCloaked(window)
            && !DesktopClasses.Contains(className);
    }

    private static bool IsCloaked(nint window)
    {
        return NativeMethods.DwmGetWindowAttribute(window, NativeMethods.DwmwaCloaked, out int cloaked, sizeof(int)) == 0 && cloaked != 0;
    }

    internal static string ClassName(nint window)
    {
        char[] name = new char[64];
        int length = NativeMethods.GetClassName(window, name, name.Length);
        return new string(name, 0, length);
    }
}
