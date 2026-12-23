namespace Core.Stats;

// TODO: replace with his real hunger, energy, mood, bond and age before a release.
public class MockStats(TimeProvider time)
{
    private const int DaysToGrow = 26;

    private static readonly IReadOnlyList<Sample> Samples =
    [
        new(DaysHere: 7, Food: 60, HungryAt: new(18, 40), Energy: 70, Mood: 80, Bond: 28),
        new(DaysHere: 7, Food: 0, HungryAt: new(12, 10), Energy: 15, Mood: 28, Bond: 28),
        new(DaysHere: DaysToGrow, Food: 60, HungryAt: new(18, 40), Energy: 70, Mood: 80, Bond: 90),
    ];

    private int _shown;

    public event Action? Changed;

    public DogStats Current
    {
        get
        {
            Sample sample = Samples[_shown];
            DateOnly today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
            DateOnly cameOn = today.AddDays(-sample.DaysHere);
            return new DogStats
            {
                Today = today,
                CameOn = cameOn,
                GrownOn = cameOn.AddDays(DaysToGrow),
                Food = sample.Food,
                HungryAt = sample.HungryAt,
                Energy = sample.Energy,
                Mood = sample.Mood,
                PettedAt = new TimeOnly(14, 20),
                Bond = sample.Bond,
            };
        }
    }

    public void ShowNext()
    {
        _shown = (_shown + 1) % Samples.Count;
        Changed?.Invoke();
    }

    private sealed record Sample(int DaysHere, int Food, TimeOnly HungryAt, int Energy, int Mood, int Bond);
}
