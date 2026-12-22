using Avalonia.Controls;
using Avalonia.Threading;

using Core.Interfaces;
using Core.Settings;

namespace App.Services;

public class AlwaysOnTopWatcher(IAlwaysOnTop alwaysOnTop, RondaSettings settings)
{
    public void Watch(Window window)
    {
        nint? handle = window.TryGetPlatformHandle()?.Handle;
        if (handle is null)
        {
            return;
        }

        DispatcherTimer timer = new() { Interval = settings.AlwaysOnTopCheckInterval };
        timer.Tick += (_, _) => alwaysOnTop.KeepOnTop(handle.Value);
        timer.Start();
    }
}
