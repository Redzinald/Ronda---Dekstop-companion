using Avalonia.Controls;
using Avalonia.Threading;

using App.Extensions;

using Core.Hiding;
using Core.Pet;
using Core.Settings;

namespace App.Services;

public class FullscreenWatcher(FullscreenHiding hiding, RondaSettings settings)
{
    public void Watch(Window window, Func<Coordinates> ronda)
    {
        hiding.Changed += () => window.ShowWhen(!hiding.IsHidden);

        DispatcherTimer timer = new() { Interval = settings.FullscreenCheckInterval };
        timer.Tick += (_, _) => hiding.Check(ronda());
        timer.Start();
    }
}
