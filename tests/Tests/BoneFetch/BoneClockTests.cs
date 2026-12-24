using Core.BoneFetch;

using Tests.Stats;

namespace Tests.BoneFetch;

public class BoneClockTests
{
    [Theory]
    [InlineData(20, 0, 40)]
    [InlineData(60, 0, 25)]
    [InlineData(100, 0, 10)]
    [InlineData(100, 100, 5)]
    [InlineData(20, 100, 20)]
    public void ABoneComesSoonerTheHappierHeIsAndTheStrongerTheBond(double mood, double bond, double minutes)
    {
        MeterScene scene = new(mood: mood, bond: bond);
        BoneClock clock = NewClock(scene);
        TakeTheQuickOnes(clock);

        Assert.Equal(minutes, MinutesUntilDue(scene, clock), 0.1);
    }

    [Fact]
    public void TimeWithAHighMoodCountsForMore()
    {
        MeterScene scene = new(mood: 100);
        BoneClock clock = NewClock(scene);
        TakeTheQuickOnes(clock);
        Run(scene, clock, TimeSpan.FromMinutes(5));

        scene.Meters.SetForDebugging(energy: 100, mood: 20);

        Assert.Equal(20, MinutesUntilDue(scene, clock), 0.1);
    }

    [Fact]
    public void RestartingTheAppKeepsTheWaitAndTheDaysCount()
    {
        MeterScene scene = new(mood: 100);
        BoneClock clock = NewClock(scene);
        TakeTheQuickOnes(clock);
        Run(scene, clock, TimeSpan.FromMinutes(6));

        Assert.Equal(4, MinutesUntilDue(scene, NewClock(scene)), 0.1);
    }

    [Fact]
    public void TheQuickOnesComeBackTheNextDay()
    {
        MeterScene scene = new(mood: 100);
        BoneClock clock = NewClock(scene);
        TakeTheQuickOnes(clock);

        scene.Time.Advance(TimeSpan.FromDays(1));

        Assert.Equal(5, MinutesUntilDue(scene, clock), 0.1);
    }

    [Fact]
    public void TheTimeThePcSleptDoesNotCount()
    {
        MeterScene scene = new(mood: 100);
        BoneClock clock = NewClock(scene);

        scene.Time.Advance(TimeSpan.FromHours(3));
        clock.Step();

        Assert.False(clock.IsDue);
    }

    private static BoneClock NewClock(MeterScene scene)
    {
        return new BoneClock(scene.Store, scene.Meters, scene.Time, scene.Settings);
    }

    private static void TakeTheQuickOnes(BoneClock clock)
    {
        for (int taken = 0; taken < 3; taken++)
        {
            clock.CountTaken();
        }
    }

    private static void Run(MeterScene scene, BoneClock clock, TimeSpan duration)
    {
        for (TimeSpan ran = TimeSpan.Zero; ran < duration; ran += TimeSpan.FromSeconds(1))
        {
            scene.Time.Advance(TimeSpan.FromSeconds(1));
            clock.Step();
        }
    }

    private static double MinutesUntilDue(MeterScene scene, BoneClock clock)
    {
        clock.Step();
        double minutes = 0;
        while (!clock.IsDue && minutes < 60)
        {
            Run(scene, clock, TimeSpan.FromSeconds(1));
            minutes += 1 / 60.0;
        }

        return minutes;
    }
}
