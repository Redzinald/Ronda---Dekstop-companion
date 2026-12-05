using Core.Abstractions;

namespace Platform.Windows;

public class WindowsClickThrough : IClickThrough
{
    public void LetClicksThrough(nint window, bool letThrough)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        int style = NativeMethods.GetWindowLong(window, NativeMethods.GwlExStyle);
        int layered = style | NativeMethods.WsExLayered;
        int wanted = letThrough ? layered | NativeMethods.WsExTransparent : layered & ~NativeMethods.WsExTransparent;
        if (wanted == style)
        {
            return;
        }

        _ = NativeMethods.SetWindowLong(window, NativeMethods.GwlExStyle, wanted);
        if ((style & NativeMethods.WsExLayered) == 0)
        {
            _ = NativeMethods.SetLayeredWindowAttributes(window, 0, 255, NativeMethods.LwaAlpha);
        }
    }
}
