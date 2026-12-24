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
    private DateTimeOffset? _next;

    public PresentSchedule(Meters meters, IPetMemoryStore store, TimeProvider time, RondaSettings settings, Random random)
    {
        _meters = meters;
        _store = store;
        _time = time;
        _settings = settings;
        _random = random;
        _next = store.Load().NextPresentAt;
        meters.Changed += PlanTheFirst;
        PlanTheFirst();
    }

    public bool IsDue => IsCloseEnough && _time.GetUtcNow() >= _next;

    private bool IsCloseEnough => _meters.Bond >= _settings.PresentFromBond;

    public void PlanNext()
    {
        PlanAt(_time.GetUtcNow() + _random.Between(_settings.PresentEveryMin, _settings.PresentEveryMax));
    }

    public void MakeDue()
    {
        PlanAt(_time.GetUtcNow());
    }

    private void PlanTheFirst()
    {
        if (_next is null && IsCloseEnough)
        {
            PlanNext();
        }
    }

    private void PlanAt(DateTimeOffset next)
    {
        _next = next;
        _ = _store.Change(memory => memory with { NextPresentAt = next });
    }
}
