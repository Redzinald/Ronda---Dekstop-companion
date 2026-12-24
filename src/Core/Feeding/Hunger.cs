using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Feeding;

public class Hunger(IPetMemoryStore store, TimeProvider time, RondaSettings settings)
{
    private PetMemory _memory = store.Load();

    public TimeSpan FullFor
    {
        get
        {
            TimeSpan left = (HungryAt ?? DateTimeOffset.MinValue) - time.GetUtcNow();
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }
    }

    public DateTimeOffset? HungryAt => _memory.LastMealAt is { } lastMeal && lastMeal <= time.GetUtcNow() ? lastMeal + settings.MealEvery : null;

    public bool IsFull => FullFor > TimeSpan.Zero;

    public void Ate()
    {
        SetLastMeal(time.GetUtcNow());
    }

    public void SetLastMeal(DateTimeOffset at)
    {
        _memory = store.Load() with { LastMealAt = at };
        store.Save(_memory);
    }

    public TimeSpan HungryBetween(DateTimeOffset from, DateTimeOffset to)
    {
        DateTimeOffset hungryFrom = HungryAt is { } hungryAt && hungryAt > from ? hungryAt : from;
        return to > hungryFrom ? to - hungryFrom : TimeSpan.Zero;
    }
}
