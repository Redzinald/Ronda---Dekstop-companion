using Core.Settings;

namespace Core.Menu;

public class DayNightClock(TimeProvider time, RondaSettings settings)
{
    private DayOrNight? _forced;

    public event Action? ForcedChanged;

    public DayOrNight? Forced
    {
        get => _forced;
        set
        {
            _forced = value;
            ForcedChanged?.Invoke();
        }
    }

    public void SwitchLook()
    {
        Forced = Now() == DayOrNight.Day ? DayOrNight.Night : DayOrNight.Day;
    }

    public DayOrNight Now()
    {
        if (Forced is { } forced)
        {
            return forced;
        }

        TimeOnly now = TimeOnly.FromDateTime(time.GetLocalNow().DateTime);
        return now.IsBetween(settings.NightStarts, settings.NightEnds) ? DayOrNight.Night : DayOrNight.Day;
    }
}
