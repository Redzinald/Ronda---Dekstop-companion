using Core.Chance;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;
using Core.Stats;

namespace Core.Presents;

public class PresentSchedule
{
    private readonly Meters _meters;
    private readonly IPetMemoryStore _store;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private int _givenUpToBond;
    private DateTimeOffset? _dailyAt;
    private DateOnly? _dailyTakenOn;

    public PresentSchedule(Meters meters, IPetMemoryStore store, TimeProvider time, RondaSettings settings, Random random)
    {
        _meters = meters;
        _store = store;
        _time = time;
        _settings = settings;
        _random = random;

        PetMemory memory = store.Load();
        _givenUpToBond = memory.PresentsGivenUpToBond;
        _dailyAt = memory.DailyParcelAt;
        _dailyTakenOn = memory.DailyParcelTakenOn;
        meters.Changed += PlanTheDailyOne;
        PlanTheDailyOne();
    }

    public bool IsDue => ReachedBond is not null || IsDailyDue;

    private int? ReachedBond => _settings.PresentsAtBond
        .Where(bond => bond > _givenUpToBond && bond <= _meters.Bond)
        .Select(bond => (int?)bond)
        .Min();

    private bool IsDailyDue => _dailyAt is { } at && _time.GetUtcNow() >= at;

    private DateOnly Today => DateOnly.FromDateTime(_time.GetLocalNow().DateTime);

    public PresentKind Take()
    {
        if (ReachedBond is { } bond)
        {
            _givenUpToBond = bond;
            Save();
            return PresentKind.Clothes;
        }

        if (!IsDailyDue)
        {
            return PresentKind.Clothes;
        }

        _dailyAt = null;
        _dailyTakenOn = Today;
        Save();
        return PresentKind.Bones;
    }

    public void ForgetGiven()
    {
        _givenUpToBond = 0;
        Save();
    }

    private void PlanTheDailyOne()
    {
        if (_dailyAt is null && _dailyTakenOn != Today)
        {
            _dailyAt = _time.GetUtcNow() + _random.Between(TimeSpan.Zero, _settings.DailyParcelWithin);
            Save();
        }
    }

    private void Save()
    {
        _ = _store.Change(memory => memory with { PresentsGivenUpToBond = _givenUpToBond, DailyParcelAt = _dailyAt, DailyParcelTakenOn = _dailyTakenOn });
    }
}
