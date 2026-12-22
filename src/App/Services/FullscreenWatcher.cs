using Avalonia.Controls;
using Avalonia.Threading;

using Core.Hiding;
using Core.Settings;

namespace App.Services;

public class FullscreenWatcher(FullscreenHiding hiding, RondaSettings settings)
{
    public void Watch(Window window)
    {
        hiding.Changed += () =>
        {
            if (hiding.IsHidden)
            {
                window.Hide();
            }
            else
            {
                window.Show();
            }
        };

        DispatcherTimer timer = new() { Interval = settings.FullscreenCheckInterval };
        timer.Tick += (_, _) => hiding.Check();
        timer.Start();
    }
}