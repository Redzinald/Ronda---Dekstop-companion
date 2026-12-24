namespace Core.Stats;

public record MeterMemory
{
    public DateTimeOffset At { get; init; }

    public DateOnly CameOn { get; init; }

    public double Energy { get; init; }

    public bool IsCrashed { get; init; }

    public double Mood { get; init; }

    public double BondWhenLastCaredFor { get; init; }

    public DateOnly LastCaredForOn { get; init; }

    public double BondGainedThatDay { get; init; }

    public IReadOnlyList<Care> CaredForThatDayWith { get; init; } = [];

    public int MissedDays { get; init; }

    public DateTimeOffset? LastUsedAt { get; init; }

    public TimeSpan MealWaitedFor { get; init; }

    public IReadOnlyList<DoneLately> DoneLately { get; init; } = [];

    public Care? LastCare { get; init; }

    public DateTimeOffset? LastCareAt { get; init; }
}
