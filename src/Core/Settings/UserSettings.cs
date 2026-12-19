using Core.Energy;

namespace Core.Settings;

public record UserSettings
{
    public EnergyLevel Energy { get; init; } = EnergyLevel.High;

    public int Volume { get; init; } = 50;

    public bool IsMuted { get; init; }

    public bool StartsWithWindows { get; init; } = true;
}
