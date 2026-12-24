using System.Runtime.InteropServices;

using Core.Interfaces;

namespace Platform.Windows;

public class WindowsIdleMonitor : IIdleMonitor
{
    public TimeSpan IdleFor
    {
        get
        {
            NativeLastInputInfo info = new() { Size = (uint)Marshal.SizeOf<NativeLastInputInfo>() };
            if (!OperatingSystem.IsWindows() || !NativeMethods.GetLastInputInfo(ref info))
            {
                return TimeSpan.Zero;
            }

            uint idle = unchecked(NativeMethods.GetTickCount() - info.TickCount);
            return TimeSpan.FromMilliseconds(idle);
        }
    }
}
