using Core.Energy;

namespace Core.Settings;

public record UserSettings
{
    public EnergyLevel Energy { get; init; } = EnergyLevel.High;

    public bool IsMuted { get; init; }
}
