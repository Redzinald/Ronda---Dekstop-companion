using Avalonia.Threading;

using Core.Interfaces;
using Core.Settings;
using Core.Stats;

namespace App.Services;

public class MeterTicker(Meters meters, IPetMemoryStore petMemory, ISettingsStore userSettings, RondaSettings settings)
{
    public void Start()
    {
        DispatcherTimer timer = new() { Interval = settings.MetersCheckInterval };
        timer.Tick += (_, _) => Step();
        timer.Start();
        Step();
    }

    private void Step()
    {
        meters.Step();
        petMemory.SaveUnsaved();
        userSettings.SaveUnsaved();
    }
}
