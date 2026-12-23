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

            uint idle = unchecked((uint)Environment.TickCount - info.TickCount);
            return TimeSpan.FromMilliseconds(idle);
        }
    }
}
