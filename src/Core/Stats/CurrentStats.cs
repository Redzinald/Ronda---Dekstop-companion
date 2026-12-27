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
        Food = (int)Math.Ceiling(Meters.Full * (hunger.HungryIn / settings.FoodEmptyAfter)),
        HungryAt = ClockAt(hunger.HungryAt),
        Energy = (int)meters.Energy,
        AsleepUntil = WholeMinuteAfter(ClockAt(meters.AsleepUntil)),
        Mood = (int)meters.Mood,
        Bond = (int)meters.Bond,
        LastCare = meters.LastCare,
        LastCareAt = ClockAt(meters.LastCareAt),
    };

    private static TimeOnly? WholeMinuteAfter(TimeOnly? at)
    {
        return at is { } clock ? new TimeOnly(clock.Hour, clock.Minute).AddMinutes(clock.Ticks % TimeSpan.TicksPerMinute == 0 ? 0 : 1) : null;
    }

    private TimeOnly? ClockAt(DateTimeOffset? at)
    {
        return at is { } moment ? TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(moment, time.LocalTimeZone).DateTime) : null;
    }
}
