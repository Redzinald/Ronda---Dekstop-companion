using Core.Feeding;
using Core.Presents;
using Core.Settings;

namespace Core.Stats;

public class DebugStats(Meters meters, Hunger hunger, PresentSchedule presents, TimeProvider time, RondaSettings settings)
{
    private static readonly IReadOnlyList<Sample> Samples =
    [
        new(),
        new(Energy: 19),
        new(Energy: 0),
        new(Mood: 10),
        new(IsHungry: true),
        new(Bond: 60),
    ];

    private int _next;

    public void SetNext()
    {
        Sample sample = Samples[_next];
        _next = (_next + 1) % Samples.Count;
        hunger.SetLastMeal(time.GetUtcNow() - (sample.IsHungry ? settings.FoodEmptyAfter : TimeSpan.Zero));
        meters.SetForDebugging(sample.Energy, sample.Mood, sample.Bond);
        if (sample.Bond is not null)
        {
            presents.ForgetGiven();
        }
    }

    private sealed record Sample(double Energy = Meters.Full, double Mood = Meters.Full, double? Bond = null, bool IsHungry = false);
}
