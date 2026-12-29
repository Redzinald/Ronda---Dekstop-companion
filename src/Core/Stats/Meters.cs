using Core.Feeding;
using Core.Hiding;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;
using Core.Tricks;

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
        ForgetMealWaitUnlessHungry();
        PassTimeAway();
    }

    public event Action? Changed;

    public double Energy => _memory.Energy;

    public bool IsTired => Energy < _settings.EnergyLowBelow;

    public bool IsCrashed => _memory.IsCrashed;

    public DateTimeOffset? AsleepUntil => IsCrashed && _pet.State is PetState.Resting or PetState.Sleeping
        ? _memory.At + TimeSpan.FromMinutes((_settings.CrashSleepsUntil - Energy) / _settings.EnergyPerMinuteAsleep)
        : null;

    public double Mood => _memory.Mood;

    public bool IsSad => Mood < _settings.MoodLowBelow;

    public bool IsHappy => Mood > _settings.MoodHighAbove;

    public bool IsHungry => _hunger.IsHungry;

    public bool IsTooHungryToPlay => _hunger.IsTooHungryToPlay;

    public bool WantsToPlay => !IsTired && !IsTooHungryToPlay;

    public double Bond => Limit(_memory.BondWhenLastCaredFor - BondLost());

    public DateOnly CameOn => _memory.CameOn;

    public Care? LastCare => _memory.LastCare;

    public DateTimeOffset? LastCareAt => _memory.LastCareAt;

    private DateOnly Today => DayOf(_time.GetUtcNow());

    private bool IsPcInUse => _idle.IdleFor < _settings.PcInUseWithin;

    public void Step()
    {
        CatchUp();
        NoticeYou();
        if (_savedAt is not { } savedAt || (_time.GetUtcNow() - savedAt).Duration() >= _settings.MetersSaveEvery)
        {
            Save();
        }

        Changed?.Invoke();
    }

    public void Enjoy(Care care, Trick? trick = null)
    {
        CatchUp();
        DateTimeOffset now = _time.GetUtcNow();
        DateOnly today = Today;
        bool isFirstToday = _memory.LastCaredForOn != today;
        double gainedToday = isFirstToday ? 0 : _memory.BondGainedThatDay;
        IReadOnlyList<Care> caredForWith = isFirstToday ? [] : _memory.CaredForThatDayWith;
        double gain = caredForWith.Contains(care) ? 0 : Math.Clamp(_settings.BondMostPerDay - gainedToday, 0, BondFromCare());
        int timesBefore = TimesLately(care, trick);
        SetEnergy(_memory.Energy + (trick is { } done ? _settings.EnergyFromTrick.GetValueOrDefault(done) : _settings.EnergyFromCare.GetValueOrDefault(care)));
        _hunger.UseFood(_settings.FoodUsedByCare.GetValueOrDefault(care));
        _memory = _memory with
        {
            Mood = Limit(_memory.Mood + (MoodFrom(care) * KeptOnRepeat(care, timesBefore))),
            BondWhenLastCaredFor = Limit(Bond + gain),
            LastCaredForOn = today,
            BondGainedThatDay = gainedToday + gain,
            CaredForThatDayWith = [.. caredForWith.Union([care])],
            MissedDays = 0,
            MealWaitedFor = care == Care.Meal ? TimeSpan.Zero : _memory.MealWaitedFor,
            DoneLately = DoneLatelyWith(care, trick),
            LastCare = care,
            LastCareAt = now,
        };
        SaveAndTell();
    }

    public void EnjoySnack(Trick? forTrick = null)
    {
        CatchUp();
        _hunger.AddFood(_settings.FoodFromSnack);
        ForgetMealWaitUnlessHungry();
        if (forTrick is not null)
        {
            CheerUp(_settings.MoodFromTreat * KeptOnRepeat(Care.Trick, TimesLately(Care.Trick, forTrick) - 1));
        }
        else
        {
            CheerUp(_settings.MoodFromSnack * KeptOnRepeat(Care.Snack, TimesLately(Care.Snack)));
            _memory = _memory with { DoneLately = DoneLatelyWith(Care.Snack) };
        }

        SaveAndTell();
    }

    public void EnjoyGoodSleep()
    {
        CatchUp();
        CheerUp(_settings.MoodFromGoodSleep);
        SaveAndTell();
    }

    public void SetOutForABone()
    {
        CatchUp();
        SetEnergy(_memory.Energy + _settings.EnergyPerBoneTrip);
        SaveAndTell();
    }

    public void GetTiredFrom(Trick failed)
    {
        CatchUp();
        SetEnergy(_memory.Energy + _settings.EnergyFromTrick.GetValueOrDefault(failed));
        SaveAndTell();
    }

    public void SetForDebugging(double energy, double mood, double? bond = null)
    {
        CatchUp();
        SetEnergy(energy);
        _memory = _memory with { Mood = mood };
        if (bond is { } newBond)
        {
            _memory = _memory with { BondWhenLastCaredFor = newBond, LastCaredForOn = Today, BondGainedThatDay = 0, CaredForThatDayWith = [], MissedDays = 0 };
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
        TimeSpan passed = _time.GetUtcNow() - _memory.At;
        if (passed > _settings.MetersAwayAfter)
        {
            PassTimeAway();
            return;
        }

        if (passed > TimeSpan.Zero && IsHungry && IsPcInUse)
        {
            _memory = _memory with { MealWaitedFor = _memory.MealWaitedFor + passed };
        }

        PassTime(EnergyPerMinuteNow(), moodDrops: _pet.State != PetState.Sleeping);
    }

    private void ForgetMealWaitUnlessHungry()
    {
        if (!IsHungry)
        {
            _memory = _memory with { MealWaitedFor = TimeSpan.Zero };
        }
    }

    private void PassTimeAway()
    {
        PassTime(_settings.EnergyPerMinuteAsleep, moodDrops: true);
    }

    private void NoticeYou()
    {
        DateTimeOffset usedAt = _time.GetUtcNow() - _idle.IdleFor;
        if (_memory.LastUsedAt is { } before)
        {
            if (usedAt <= before)
            {
                return;
            }

            if (usedAt - before >= _settings.MissesYouAfter)
            {
                CheerUp(_settings.MoodFromSeeingYouAgain);
            }

            DateOnly dayBefore = DayOf(before);
            if (dayBefore < DayOf(usedAt) && dayBefore > _memory.LastCaredForOn)
            {
                _memory = _memory with { MissedDays = _memory.MissedDays + 1 };
            }
        }

        _memory = _memory with { LastUsedAt = usedAt };
    }

    private void CheerUp(double mood)
    {
        _memory = _memory with { Mood = Limit(_memory.Mood + mood) };
    }

    private double MoodFrom(Care care)
    {
        return care == Care.Meal && _memory.MealWaitedFor > _settings.MealIsLateAfter
            ? _settings.MoodFromLateMeal
            : _settings.MoodFromCare.GetValueOrDefault(care);
    }

    private double KeptOnRepeat(Care care, int timesBefore)
    {
        return Math.Pow(_settings.MoodKeptOnRepeat.GetValueOrDefault(care, 1), Math.Max(0, timesBefore));
    }

    private int TimesLately(Care care, Trick? trick = null)
    {
        return DoneWithinRepeats().FirstOrDefault(done => done.Care == care && done.Trick == trick)?.Times ?? 0;
    }

    private IReadOnlyList<DoneLately> DoneLatelyWith(Care care, Trick? trick = null)
    {
        DoneLately once = new(care, trick, TimesLately(care, trick) + 1, _time.GetUtcNow());
        return [.. DoneWithinRepeats().Where(done => done.Care != care || done.Trick != trick), once];
    }

    private IEnumerable<DoneLately> DoneWithinRepeats()
    {
        return _memory.DoneLately.Where(done => _time.GetUtcNow() - done.LastAt < _settings.RepeatsWithin);
    }

    private double BondFromCare()
    {
        return _settings.BondPerCare * (IsHappy ? _settings.BondGrowsFasterWhenHappy : 1);
    }

    private double EnergyPerMinuteNow()
    {
        if (_hiding.IsHidden)
        {
            return _settings.EnergyPerMinuteHidden;
        }

        if (_pet.State == PetState.Sleeping)
        {
            return _settings.EnergyPerMinuteAsleep;
        }

        double whileUsed = IsPcInUse ? _settings.EnergyPerMinuteWhilePcInUse : 0;
        double whileMoving = _pet.State switch
        {
            PetState.Walk => _settings.EnergyPerMinuteWalking,
            PetState.Tugging => _settings.EnergyPerMinuteTugging,
            PetState.PlayingWithDuck => _settings.EnergyPerMinuteWithDuck,
            _ => 0,
        };
        return whileUsed + whileMoving;
    }

    private void PassTime(double energyPerMinute, bool moodDrops)
    {
        DateTimeOffset now = _time.GetUtcNow();
        if (now > _memory.At)
        {
            TimeSpan passed = now - _memory.At;
            TimeSpan felt = passed + (_hunger.HungryBetween(_memory.At, now) * (_settings.DropsFasterWhenHungry - 1));
            double energy = energyPerMinute * (energyPerMinute < 0 ? felt : passed).TotalMinutes;
            SetEnergy(_memory.Energy + energy);
            if (moodDrops)
            {
                CheerUp(-Full * (felt / _settings.MoodEmptyAfter));
            }
        }

        _memory = _memory with { At = now };
    }

    private void SetEnergy(double energy)
    {
        double limited = Limit(energy);
        _memory = _memory with { Energy = limited, IsCrashed = limited <= 0 || (_memory.IsCrashed && limited < _settings.CrashSleepsUntil) };
    }

    private double BondLost()
    {
        return _settings.BondLostPerMissedDay * Math.Max(0, _memory.MissedDays - _settings.BondFreeMissedDays);
    }

    private DateOnly DayOf(DateTimeOffset at)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, _time.LocalTimeZone).DateTime);
    }

    private static double Limit(double value)
    {
        return Math.Clamp(value, 0, Full);
    }
}
