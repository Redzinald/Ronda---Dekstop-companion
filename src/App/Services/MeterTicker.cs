using Avalonia.Threading;

using Core.Settings;
using Core.Stats;

namespace App.Services;

public class MeterTicker(Meters meters, RondaSettings settings)
{
    public void Start()
    {
        DispatcherTimer timer = new() { Interval = settings.MetersCheckInterval };
        timer.Tick += (_, _) => meters.Step();
        timer.Start();
        meters.Step();
    }
}
