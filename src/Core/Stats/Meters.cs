using Core.Feeding;
using Core.Hiding;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Stats;

public class Meters
{
    public const double Full = 100;

    private readonly IPetMemoryStore _store;
    private readonly Hunger _hunger;
    private readonly PetStateMachine _pet;
    private readonly IIdleMonitor _idle;
    private readonly FullscreenHiding _hiding;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private MeterMemory _memory;
    private DateTimeOffset? _savedAt;

    public Meters(IPetMemoryStore store, Hunger hunger, PetStateMachine pet, IIdleMonitor idle, FullscreenHiding hiding, TimeProvider time, RondaSettings settings)
    {
        _store = store;
        _hunger = hunger;
        _pet = pet;
        _idle = idle;
        _hiding = hiding;
        _time = time;
        _settings = settings;
        _memory = store.Load().Meters ?? FirstRun();
        PassTime(settings.EnergyPerMinuteAsleep);
    }

    public event Action? Changed;

    public double Energy => _memory.Energy;

    public bool IsTired => Energy < _settings.EnergyLowBelow;

    public bool IsCrashed => _memory.IsCrashed;

    public DateTimeOffset? AsleepUntil => IsCrashed && _pet.State is PetState.Resting or PetState.Sleeping
        ? _memory.At + TimeSpan.FromMinutes((Full - Energy) / _settings.EnergyPerMinuteAsleep)
        : null;

    public double Mood => _memory.Mood;

    public bool IsSad => Mood < _settings.MoodLowBelow;

    public double Bond => Limit(_memory.BondWhenLastCaredFor - BondLost());

    public DateOnly CameOn => _memory.CameOn;

    public Care? LastCare => _memory.LastCare;

    public DateTimeOffset? LastCareAt => _memory.LastCareAt;

    private DateOnly Today => DateOnly.FromDateTime(_time.GetLocalNow().DateTime);

    public void Step()
    {
        CatchUp();
        if (_savedAt is not { } savedAt || (_time.GetUtcNow() - savedAt).Duration() >= _settings.MetersSaveEvery)
        {
            Save();
        }

        Changed?.Invoke();
    }

    public void Enjoy(Care care)
    {
        CatchUp();
        DateOnly today = Today;
        double gainedToday = _memory.LastCaredForOn == today ? _memory.BondGainedThatDay : 0;
        double gain = Math.Clamp(_settings.BondMostPerDay - gainedToday, 0, _settings.BondPerCare);
        SetEnergy(_memory.Energy + _settings.EnergyFromCare.GetValueOrDefault(care));
        _hunger.UseFood(_settings.FoodUsedByCare.GetValueOrDefault(care));
        _memory = _memory with
        {
            Mood = Limit(_memory.Mood + _settings.MoodFromCare.GetValueOrDefault(care)),
            BondWhenLastCaredFor = Limit(Bond + gain),
            LastCaredForOn = today,
            BondGainedThatDay = gainedToday + gain,
            LastCare = care,
            LastCareAt = _time.GetUtcNow(),
        };
        SaveAndTell();
    }

    public void SetOutForABone()
    {
        CatchUp();
        SetEnergy(_memory.Energy + _settings.EnergyPerBoneTrip);
        SaveAndTell();
    }

    public void SetForDebugging(double energy, double mood, double? bond = null)
    {
        CatchUp();
        SetEnergy(energy);
        _memory = _memory with { Mood = mood };
        if (bond is { } newBond)
        {
            _memory = _memory with { BondWhenLastCaredFor = newBond, LastCaredForOn = Today, BondGainedThatDay = 0 };
        }

        SaveAndTell();
    }

    public void Save()
    {
        _ = _store.Change(memory => memory with { Meters = _memory });
        _savedAt = _time.GetUtcNow();
    }

    private void SaveAndTell()
    {
        Save();
        Changed?.Invoke();
    }

    private MeterMemory FirstRun()
    {
        return new MeterMemory
        {
            At = _time.GetUtcNow(),
            CameOn = Today,
            Energy = _settings.EnergyAtFirst,
            Mood = _settings.MoodAtFirst,
            BondWhenLastCaredFor = _settings.BondAtFirst,
            LastCaredForOn = Today,
        };
    }

    private void CatchUp()
    {
        bool wasAway = _time.GetUtcNow() - _memory.At > _settings.MetersAwayAfter;
        PassTime(wasAway ? _settings.EnergyPerMinuteAsleep : EnergyPerMinuteNow());
    }

    private double EnergyPerMinuteNow()
    {
        if (_hiding.IsHidden)
        {
            return 0;
        }

        if (_pet.State == PetState.Sleeping)
        {
            return _settings.EnergyPerMinuteAsleep;
        }

        double whileUsed = _idle.IdleFor < _settings.PcInUseWithin ? _settings.EnergyPerMinuteWhilePcInUse : 0;
        double whileWalking = _pet.State == PetState.Walk ? _settings.EnergyPerMinuteWalking : 0;
        return whileUsed + whileWalking;
    }

    private void PassTime(double energyPerMinute)
    {
        DateTimeOffset now = _time.GetUtcNow();
        if (now > _memory.At)
        {
            TimeSpan passed = now - _memory.At;
            TimeSpan felt = passed + (_hunger.HungryBetween(_memory.At, now) * (_settings.DropsFasterWhenHungry - 1));
            double energy = energyPerMinute * (energyPerMinute < 0 ? felt : passed).TotalMinutes;
            SetEnergy(_memory.Energy + energy);
            _memory = _memory with { Mood = Limit(_memory.Mood - (Full * (felt / _settings.MoodEmptyAfter))) };
        }

        _memory = _memory with { At = now };
    }

    private void SetEnergy(double energy)
    {
        double limited = Limit(energy);
        _memory = _memory with { Energy = limited, IsCrashed = limited <= 0 || (_memory.IsCrashed && limited < Full) };
    }

    private double BondLost()
    {
        int daysMissed = Today.DayNumber - _memory.LastCaredForOn.DayNumber - 1;
        return _settings.BondLostPerMissedDay * Math.Max(0, daysMissed - _settings.BondFreeMissedDays);
    }

    private static double Limit(double value)
    {
        return Math.Clamp(value, 0, Full);
    }
}
