using Core.Interfaces;

namespace Platform.Windows;

public class WindowsAlwaysOnTop : IAlwaysOnTop
{
    public void KeepOnTop(IReadOnlyList<nint> bottomToTop)
    {
        if (!OperatingSystem.IsWindows() || IsInOrder(bottomToTop))
        {
            return;
        }

        foreach (nint window in bottomToTop)
        {
            _ = NativeMethods.SetWindowPos(window, NativeMethods.HwndTopmost, 0, 0, 0, 0, NativeMethods.SwpNoSize | NativeMethods.SwpNoMove | NativeMethods.SwpNoActivate);
        }
    }

    private static bool IsInOrder(IReadOnlyList<nint> bottomToTop)
    {
        List<nint> frontToBack = [];
        _ = NativeMethods.EnumWindows((window, _) =>
        {
            if (bottomToTop.Contains(window))
            {
                frontToBack.Add(window);
            }

            return true;
        }, 0);
        return bottomToTop.All(IsTopmost) && frontToBack.SequenceEqual(bottomToTop.Reverse());
    }

    private static bool IsTopmost(nint window)
    {
        return (NativeMethods.GetWindowLong(window, NativeMethods.GwlExStyle) & NativeMethods.WsExTopmost) != 0;
    }
}
