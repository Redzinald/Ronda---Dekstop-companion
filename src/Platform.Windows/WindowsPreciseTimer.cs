using Core.Interfaces;

namespace Platform.Windows;

public class WindowsPreciseTimer : IPreciseTimer
{
    private readonly nint _timer = OperatingSystem.IsWindows()
        ? NativeMethods.CreateWaitableTimerEx(0, 0, NativeMethods.CreateWaitableTimerHighResolution, NativeMethods.TimerAllAccess)
        : 0;

    public void Wait(TimeSpan duration)
    {
        long dueTime = -duration.Ticks;
        if (_timer == 0 || !NativeMethods.SetWaitableTimer(_timer, in dueTime, 0, 0, 0, false))
        {
            Thread.Sleep(duration);
            return;
        }

        _ = NativeMethods.WaitForSingleObject(_timer, NativeMethods.Infinite);
    }
}
