using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Feeding;

public class Hunger(IPetMemoryStore store, TimeProvider time, RondaSettings settings)
{
    private PetMemory _memory = store.Load();

    public TimeSpan NextMealIn => Until(NextMealAt);

    public bool IsMealDue => NextMealIn == TimeSpan.Zero;

    public TimeSpan HungryIn => Until(HungryAt);

    public DateTimeOffset? HungryAt => NextMealAt is { } nextMeal ? _memory.HungryAt ?? nextMeal : null;

    private DateTimeOffset? NextMealAt => _memory.LastMealAt is { } lastMeal && lastMeal <= time.GetUtcNow() ? lastMeal + settings.MealEvery : null;

    public void Ate()
    {
        SetLastMeal(time.GetUtcNow());
    }

    public void SetLastMeal(DateTimeOffset at)
    {
        _memory = store.Change(memory => memory with { LastMealAt = at, HungryAt = null });
    }

    public void UseFood(double percent)
    {
        DateTimeOffset now = time.GetUtcNow();
        if (percent > 0 && HungryAt is { } hungryAt && hungryAt > now)
        {
            DateTimeOffset sooner = hungryAt - (settings.MealEvery * (percent / 100));
            _memory = store.Change(memory => memory with { HungryAt = sooner > now ? sooner : now });
        }
    }

    public TimeSpan HungryBetween(DateTimeOffset from, DateTimeOffset to)
    {
        DateTimeOffset hungryFrom = HungryAt is { } hungryAt && hungryAt > from ? hungryAt : from;
        return to > hungryFrom ? to - hungryFrom : TimeSpan.Zero;
    }

    private TimeSpan Until(DateTimeOffset? at)
    {
        return at is { } moment && moment > time.GetUtcNow() ? moment - time.GetUtcNow() : TimeSpan.Zero;
    }
}
