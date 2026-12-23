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
            if (_memory.LastMealAt is not { } lastMeal)
            {
                return TimeSpan.Zero;
            }

            TimeSpan since = time.GetUtcNow() - lastMeal;
            return since < TimeSpan.Zero || since >= settings.MealEvery ? TimeSpan.Zero : settings.MealEvery - since;
        }
    }

    public bool IsFull => FullFor > TimeSpan.Zero;

    public void Ate()
    {
        _memory = store.Load() with { LastMealAt = time.GetUtcNow() };
        store.Save(_memory);
    }
}
