using Avalonia.Controls;
using Avalonia.Threading;

using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace App.Services;

public class ClickThroughWatcher(IMouseCursor cursor, IClickThrough clickThrough, RondaSettings settings)
{
    public void Watch(Window window, Func<Coordinates, bool> catchesMouse)
    {
        nint? handle = window.TryGetPlatformHandle()?.Handle;
        if (handle is null)
        {
            return;
        }

        DispatcherTimer timer = new() { Interval = settings.CursorCheckInterval };
        timer.Tick += (_, _) =>
        {
            Coordinates? position = cursor.GetPosition();
            if (position is not null)
            {
                clickThrough.LetClicksThrough(handle.Value, !catchesMouse(position));
            }
        };
        timer.Start();
    }
}
