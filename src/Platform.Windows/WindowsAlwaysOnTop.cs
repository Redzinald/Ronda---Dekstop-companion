using Core.Interfaces;

namespace Platform.Windows;

public class WindowsAlwaysOnTop : IAlwaysOnTop
{
    public void KeepOnTop(nint window)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        int style = NativeMethods.GetWindowLong(window, NativeMethods.GwlExStyle);
        if ((style & NativeMethods.WsExTopmost) != 0)
        {
            return;
        }

        _ = NativeMethods.SetWindowPos(window, NativeMethods.HwndTopmost, 0, 0, 0, 0, NativeMethods.SwpNoSize | NativeMethods.SwpNoMove | NativeMethods.SwpNoActivate);
    }
}
