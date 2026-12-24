namespace Core.Energy;

public static class EnergyLevelExtensions
{
    public static EnergyLevel OneCalmer(this EnergyLevel level)
    {
        return level == EnergyLevel.VeryLow ? level : level - 1;
    }
}
