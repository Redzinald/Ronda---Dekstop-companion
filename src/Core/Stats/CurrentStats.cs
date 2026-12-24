using Core.Feeding;
using Core.Settings;

namespace Core.Stats;

public class CurrentStats(Meters meters, Hunger hunger, TimeProvider time, RondaSettings settings)
{
    public DogStats Value => new()
    {
        Today = DateOnly.FromDateTime(time.GetLocalNow().DateTime),
        CameOn = meters.CameOn,
        GrownOn = meters.CameOn.AddDays(settings.DaysToGrow),
        Food = (int)Math.Ceiling(Meters.Full * (hunger.FullFor / settings.MealEvery)),
        HungryAt = ClockAt(hunger.HungryAt),
        Energy = (int)meters.Energy,
        Mood = (int)meters.Mood,
        Bond = (int)meters.Bond,
        LastCare = meters.LastCare,
        LastCareAt = ClockAt(meters.LastCareAt),
    };

    private TimeOnly? ClockAt(DateTimeOffset? at)
    {
        return at is { } moment ? TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, time.LocalTimeZone).DateTime) : null;
    }
}
