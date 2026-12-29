using Core.Settings;
using Core.Stats;

namespace Core.Tricks;

public class TeachChance(CurrentStats stats, KnownTricks known, RondaSettings settings)
{
    public int PercentFor(Trick trick)
    {
        DogStats now = stats.Value;
        double care = (now.Bond + now.Mood + now.Food) / (3 * Meters.Full);
        double chance = settings.TeachChanceBase
            + (settings.TeachChanceYoung * YoungPart(now))
            + (settings.TeachChanceCare * care)
            + (settings.TeachChancePerFail * known.FailedTriesAt(trick));
        return (int)Math.Round(Math.Clamp(chance, settings.TeachChanceMin, settings.TeachChanceMax));
    }

    private double YoungPart(DogStats now)
    {
        double daysSinceHeCame = now.Today.DayNumber - now.CameOn.DayNumber;
        return settings.DaysToGrow == 0 ? 0 : Math.Clamp(1 - (daysSinceHeCame / settings.DaysToGrow), 0, 1);
    }
}
