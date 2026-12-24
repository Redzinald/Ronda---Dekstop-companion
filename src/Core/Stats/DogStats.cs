namespace Core.Stats;

public record DogStats
{
    public required DateOnly Today { get; init; }

    public required DateOnly CameOn { get; init; }

    public required DateOnly GrownOn { get; init; }

    public required int Food { get; init; }

    public required TimeOnly? HungryAt { get; init; }

    public required int Energy { get; init; }

    public required TimeOnly? AsleepUntil { get; init; }

    public required int Mood { get; init; }

    public required int Bond { get; init; }

    public required Care? LastCare { get; init; }

    public required TimeOnly? LastCareAt { get; init; }

    public bool IsGrown => Today >= GrownOn;

    public bool CameGrown => GrownOn <= CameOn;

    public bool IsHungry => Food <= 0;

    public int DaysTogether => Today.DayNumber - CameOn.DayNumber + 1;

    public int DaysUntilGrown => Math.Max(0, GrownOn.DayNumber - Today.DayNumber);
}
