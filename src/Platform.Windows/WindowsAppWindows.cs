using System.Runtime.InteropServices;

using Core.Interfaces;
using Core.Pet;
using Core.WindowGrab;

namespace Platform.Windows;

public class WindowsAppWindows : IAppWindows
{
    private nint _movedWindow;
    private Coordinates? _hiddenBorder;

    public IReadOnlyList<AppWindow> FrontToBack
    {
        get
        {
            _hiddenBorder = null;
            uint ownProcess = (uint)Environment.ProcessId;
            List<AppWindow> windows = [];
            _ = NativeMethods.EnumWindows((window, _) =>
            {
                uint process = WindowFacts.ProcessOf(window);
                if (process != ownProcess && Find(window) is { } found)
                {
                    windows.Add(found with { IsAdmin = IsAdmin(process) });
                }

                return true;
            }, 0);
            return windows;
        }
    }

    public AppWindow? Find(nint id)
    {
        int extended = NativeMethods.GetWindowLong(id, NativeMethods.GwlExStyle);
        if (!WindowFacts.CanBeSeen(id, extended, WindowFacts.ClassName(id)) || !TryGetEdges(id, out NativeRect edges))
        {
            return null;
        }

        return new AppWindow(
            id,
            edges.Left,
            edges.Top,
            edges.Right,
            edges.Bottom,
            IsForeground: NativeMethods.GetForegroundWindow() == id,
            IsMaximized: NativeMethods.IsZoomed(id),
            IsTopmost: (extended & NativeMethods.WsExTopmost) != 0);
    }

    public bool MoveTo(nint id, Coordinates topLeft)
    {
        if (_hiddenBorder is null || _movedWindow != id)
        {
            if (!TryGetEdges(id, out NativeRect edges) || !NativeMethods.GetWindowRect(id, out NativeRect whole))
            {
                return false;
            }

            _movedWindow = id;
            _hiddenBorder = new Coordinates(edges.Left - whole.Left, edges.Top - whole.Top);
        }

        (int x, int y) = topLeft - _hiddenBorder;
        return NativeMethods.SetWindowPos(id, 0, x, y, 0, 0, NativeMethods.SwpNoSize | NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate | NativeMethods.SwpAsyncWindowPos);
    }

    private static bool TryGetEdges(nint window, out NativeRect edges)
    {
        return NativeMethods.DwmGetWindowAttribute(window, NativeMethods.DwmwaExtendedFrameBounds, out edges, Marshal.SizeOf<NativeRect>()) == 0;
    }

    private static bool IsAdmin(uint processId)
    {
        nint process = NativeMethods.OpenProcess(NativeMethods.ProcessQueryLimitedInformation, false, processId);
        if (process == 0)
        {
            return true;
        }

        try
        {
            if (!NativeMethods.OpenProcessToken(process, NativeMethods.TokenQuery, out nint token))
            {
                return true;
            }

            try
            {
                return !NativeMethods.GetTokenInformation(token, NativeMethods.TokenElevation, out int elevated, sizeof(int), out _) || elevated != 0;
            }
            finally
            {
                _ = NativeMethods.CloseHandle(token);
            }
        }
        finally
        {
            _ = NativeMethods.CloseHandle(process);
        }
    }
}
