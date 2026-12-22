using Avalonia.Controls;
using Avalonia.Threading;

using Core.Interfaces;
using Core.Settings;

namespace App.Services;

public class AlwaysOnTopWatcher
{
    private readonly IAlwaysOnTop _alwaysOnTop;
    private readonly SortedDictionary<WindowLayer, nint> _bottomToTop = new();

    public AlwaysOnTopWatcher(IAlwaysOnTop alwaysOnTop, RondaSettings settings)
    {
        _alwaysOnTop = alwaysOnTop;
        DispatcherTimer timer = new() { Interval = settings.AlwaysOnTopCheckInterval };
        timer.Tick += (_, _) => KeepInOrder();
        timer.Start();
    }

    public void Watch(Window window, WindowLayer layer)
    {
        nint? handle = window.TryGetPlatformHandle()?.Handle;
        if (handle is null)
        {
            return;
        }

        _bottomToTop[layer] = handle.Value;
        window.Opened += (_, _) => KeepInOrder();
    }

    private void KeepInOrder()
    {
        _alwaysOnTop.KeepOnTop([.. _bottomToTop.Values]);
    }
}
