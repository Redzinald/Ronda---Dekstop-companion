using Core.Energy;
using Core.Settings;
using Core.Wander;

namespace Tests.Settings;

public class RondaSettingsTests
{
    [Fact]
    public void EachEnergyLevelWalksFurtherAndMoreOftenThanTheOneBelow()
    {
        IReadOnlyDictionary<EnergyLevel, WanderHabit> habits = new RondaSettings().WanderHabits;
        EnergyLevel[] levels = Enum.GetValues<EnergyLevel>();

        foreach ((EnergyLevel below, EnergyLevel above) in levels.Zip(levels.Skip(1)))
        {
            Assert.True(habits[above].EveryMin < habits[below].EveryMin);
            Assert.True(habits[above].EveryMax < habits[below].EveryMax);
            Assert.True(habits[above].CyclesMin > habits[below].CyclesMin);
            Assert.True(habits[above].CyclesMax > habits[below].CyclesMax);
        }
    }

    [Fact]
    public void EveryRangeGoesFromLowToHigh()
    {
        Assert.All(new RondaSettings().WanderHabits.Values, habit =>
        {
            Assert.True(habit.EveryMin < habit.EveryMax);
            Assert.InRange(habit.CyclesMin, 1, habit.CyclesMax);
        });
    }
}
