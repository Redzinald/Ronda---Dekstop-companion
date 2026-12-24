using Core.Interfaces;
using Core.Pet;
using Core.Settings;
using Core.Stats;

namespace Core.BoneFetch;

public class BoneClock
{
    private readonly IPetMemoryStore _store;
    private readonly Meters _meters;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private double _progress;
    private DateOnly? _takenOn;
    private int _takenThatDay;
    private long _steppedAt;
    private long _savedAt;

    public BoneClock(IPetMemoryStore store, Meters meters, TimeProvider time, RondaSettings settings)
    {
        _store = store;
        _meters = meters;
        _time = time;
        _settings = settings;

        PetMemory memory = store.Load();
        _progress = Math.Clamp(memory.BoneProgress, 0, 1);
        _takenOn = memory.BonesTakenOn;
        _takenThatDay = memory.BonesTakenThatDay;
        _steppedAt = time.GetTimestamp();
        _savedAt = _steppedAt;
    }

    public bool IsDue => _progress >= 1;

    private DateOnly Today => DateOnly.FromDateTime(_time.GetLocalNow().DateTime);

    private TimeSpan Wait
    {
        get
        {
            double happiness = (_meters.Mood - _settings.MoodLowBelow) / (Meters.Full - _settings.MoodLowBelow);
            TimeSpan wait = _settings.BoneEveryWhenLowest + ((_settings.BoneEveryWhenHappiest - _settings.BoneEveryWhenLowest) * happiness);
            double share = 1 - (_settings.BoneWaitCutAtFullBond * _meters.Bond / Meters.Full);
            bool isQuickOne = _takenOn != Today || _takenThatDay < _settings.QuickBonesPerDay;
            return wait * share * (isQuickOne ? _settings.QuickBoneWaitShare : 1);
        }
    }

    public void Step()
    {
        TimeSpan passed = _time.GetElapsedTime(_steppedAt);
        _steppedAt = _time.GetTimestamp();
        if (!IsDue && !_meters.IsSad && passed <= _settings.MetersAwayAfter)
        {
            _progress = Math.Min(1, _progress + (passed / Wait));
            if (IsDue || _time.GetElapsedTime(_savedAt) >= _settings.MetersSaveEvery)
            {
                Save();
            }
        }
    }

    public void Restart()
    {
        _progress = 0;
        Save();
    }

    public void CountTaken()
    {
        _takenThatDay = _takenOn == Today ? _takenThatDay + 1 : 1;
        _takenOn = Today;
        Save();
    }

    private void Save()
    {
        _savedAt = _time.GetTimestamp();
        _ = _store.Change(memory => memory with { BoneProgress = _progress, BonesTakenOn = _takenOn, BonesTakenThatDay = _takenThatDay });
    }
}
