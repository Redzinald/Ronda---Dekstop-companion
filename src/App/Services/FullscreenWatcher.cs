using Avalonia.Controls;
using Avalonia.Threading;

using Core.Hiding;
using Core.Pet;
using Core.Settings;

namespace App.Services;

public class FullscreenWatcher(FullscreenHiding hiding, RondaSettings settings)
{
    public void Watch(Window window, Func<Coordinates> ronda)
    {
        hiding.Changed += () =>
        {
            if (hiding.IsHidden && window.IsVisible)
            {
                window.Hide();
            }
            else if (!hiding.IsHidden && !window.IsVisible)
            {
                window.Show();
            }
        };

        DispatcherTimer timer = new() { Interval = settings.FullscreenCheckInterval };
        timer.Tick += (_, _) => hiding.Check(ronda());
        timer.Start();
    }
}
