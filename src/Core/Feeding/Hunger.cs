using Core.Interfaces;
using Core.Pet;
using Core.Settings;
using Core.Stats;

namespace Core.Feeding;

public class Hunger(IPetMemoryStore store, TimeProvider time, RondaSettings settings)
{
    private PetMemory _memory = store.Load();

    public TimeSpan NextMealIn => Until(NextMealAt);

    public bool IsMealDue => NextMealIn == TimeSpan.Zero;

    public TimeSpan HungryIn => Until(HungryAt);

    public bool IsHungry => HungryIn == TimeSpan.Zero;

    public int Food => (int)Math.Ceiling(Meters.Full * (HungryIn / settings.FoodEmptyAfter));

    public bool IsTooHungryToPlay => Food < settings.FoodLowBelow;

    public DateTimeOffset? HungryAt => HasEatenInTheFuture ? null : _memory.HungryAt ?? _memory.LastMealAt + settings.FoodEmptyAfter;

    private bool HasEatenInTheFuture => _memory.LastMealAt > time.GetUtcNow();

    private DateTimeOffset? NextMealAt => HasEatenInTheFuture ? null : _memory.LastMealAt + settings.MealEvery;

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
            DateTimeOffset sooner = hungryAt - (settings.FoodEmptyAfter * (percent / 100));
            _memory = store.Change(memory => memory with { HungryAt = sooner > now ? sooner : now });
        }
    }

    public void AddFood(double percent)
    {
        DateTimeOffset now = time.GetUtcNow();
        DateTimeOffset full = now + settings.FoodEmptyAfter;
        DateTimeOffset from = HungryAt is { } hungryAt && hungryAt > now ? hungryAt : now;
        DateTimeOffset later = from + (settings.FoodEmptyAfter * (percent / 100));
        _memory = store.Change(memory => memory with { HungryAt = later < full ? later : full });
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
