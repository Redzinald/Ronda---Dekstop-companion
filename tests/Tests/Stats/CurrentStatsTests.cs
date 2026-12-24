using Core.Pet;
using Core.Presents;
using Core.Stats;

namespace Tests.Stats;

public class CurrentStatsTests
{
    [Fact]
    public void ShowsHimGrownFromTheDayHeCame()
    {
        MeterScene scene = new();

        Assert.True(scene.Stats.IsGrown);
        Assert.True(scene.Stats.CameGrown);
        Assert.Equal(1, scene.Stats.DaysTogether);
    }

    [Theory]
    [InlineData(19.9, 19)]
    [InlineData(20, 20)]
    [InlineData(0, 0)]
    public void RoundsDownSoATiredDogNeverShowsTwenty(double energy, int shown)
    {
        Assert.Equal(shown, new MeterScene(energy: energy).Stats.Energy);
    }

    [Fact]
    public void FoodIsEmptyOnlyOnceHeIsHungry()
    {
        MeterScene scene = new(sinceLastMeal: TimeSpan.FromHours(6) - TimeSpan.FromSeconds(1));
        Assert.Equal(1, scene.Stats.Food);
        Assert.Equal(new TimeOnly(9, 0, 1), scene.Stats.HungryAt);

        scene.Time.Advance(TimeSpan.FromSeconds(1));

        Assert.True(scene.Stats.IsHungry);
        Assert.Equal(new TimeOnly(9, 0, 1), scene.Stats.HungryAt);
    }

    [Fact]
    public void SaysWhenTheLastCareWas()
    {
        MeterScene scene = new();
        scene.Time.Advance(TimeSpan.FromHours(5));

        scene.Meters.Enjoy(Care.Catch);

        Assert.Equal(Care.Catch, scene.Stats.LastCare);
        Assert.Equal(new TimeOnly(14, 0), scene.Stats.LastCareAt);
    }

    [Fact]
    public void TheDebugKeySetsRealStatesInTurn()
    {
        MeterScene scene = new(bond: 12);
        PresentSchedule presents = new(scene.Meters, scene.Store, scene.Time, scene.Settings, new Random(1));
        DebugStats debug = new(scene.Meters, scene.Hunger, presents, scene.Time, scene.Settings);

        Assert.Equal((100, 100, 100, 12), Next());
        Assert.Equal((100, 19, 100, 12), Next());
        Assert.Equal((100, 0, 100, 12), Next());
        Assert.Equal((100, 100, 10, 12), Next());
        Assert.Equal((0, 100, 100, 12), Next());
        Assert.False(presents.IsDue);
        Assert.Equal((100, 100, 100, 60), Next());
        Assert.True(presents.IsDue);
        Assert.Equal((100, 100, 100, 60), Next());

        (int Food, int Energy, int Mood, int Bond) Next()
        {
            debug.SetNext();
            return (scene.Stats.Food, scene.Stats.Energy, scene.Stats.Mood, scene.Stats.Bond);
        }
    }

    [Fact]
    public void SaysUntilWhenHeSleepsAfterACrash()
    {
        MeterScene scene = new(energy: 0);
        Assert.Null(scene.Stats.AsleepUntil);
        scene.Pet.Handle(PetEvent.RestStarted);
        scene.Pet.Handle(PetEvent.FellAsleep);
        Assert.Equal(new TimeOnly(9, 10), scene.Stats.AsleepUntil);

        scene.Run(TimeSpan.FromMinutes(5));
        Assert.Equal(new TimeOnly(9, 10), scene.Stats.AsleepUntil);

        scene.Run(TimeSpan.FromMinutes(6));
        Assert.Null(scene.Stats.AsleepUntil);
    }
}
