using Core.Animation;
using Core.Settings;

namespace Core.Stats;

public static class StatsPose
{
    public static string ClipFor(DogStats stats, RondaSettings settings)
    {
        if (stats.IsGrown)
        {
            return ClipNames.IdleLoop;
        }

        return stats.Energy < settings.EnergyLowBelow ? ClipNames.PuppyTiredLoop : ClipNames.PuppyIdleLoop;
    }
}
