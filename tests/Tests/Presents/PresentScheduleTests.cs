using Core.Presents;

using Tests.Stats;

namespace Tests.Presents;

public class PresentScheduleTests
{
    [Fact]
    public void BringsClothesOnceAtEachBond()
    {
        MeterScene scene = new();
        PresentSchedule presents = WithoutTodaysParcel(scene);
        foreach (int bond in (int[])[10, 25, 50, 75, 100])
        {
            scene.Meters.SetForDebugging(energy: 100, mood: 100, bond: bond - 0.1);
            Assert.False(presents.IsDue);

            scene.Meters.SetForDebugging(energy: 100, mood: 100, bond);
            Assert.True(presents.IsDue);
            Assert.Equal(PresentKind.Clothes, presents.Take());
            Assert.False(presents.IsDue);
        }
    }

    [Fact]
    public void ABondThatIsAlreadyHighBringsThemOneAfterAnother()
    {
        MeterScene scene = new(bond: 60);
        PresentSchedule presents = WithoutTodaysParcel(scene);

        for (int taken = 0; taken < 3; taken++)
        {
            Assert.True(presents.IsDue);
            _ = presents.Take();
        }

        Assert.False(presents.IsDue);
    }

    [Fact]
    public void DoesNotBringTheSameOneAgainAfterTheBondDroppedOrARestart()
    {
        MeterScene scene = new(bond: 10);
        PresentSchedule presents = WithoutTodaysParcel(scene);
        _ = presents.Take();

        scene.Meters.SetForDebugging(energy: 100, mood: 100, bond: 5);
        scene.Meters.SetForDebugging(energy: 100, mood: 100, bond: 12);

        Assert.False(presents.IsDue);
        Assert.False(NewSchedule(scene).IsDue);
    }

    [Fact]
    public void BringsOneParcelWithBonesADayAtARandomTimeWithinSixHours()
    {
        List<double> hours = [];
        for (int seed = 1; seed <= 20; seed++)
        {
            MeterScene scene = new();
            PresentSchedule presents = NewSchedule(scene, seed);
            hours.Add((scene.Store.Saved.DailyParcelAt!.Value - scene.Time.GetUtcNow()).TotalHours);

            scene.Time.Advance(TimeSpan.FromHours(6));
            Assert.True(presents.IsDue);
            Assert.Equal(PresentKind.Bones, presents.Take());
            scene.Meters.Step();
            Assert.Null(scene.Store.Saved.DailyParcelAt);
            Assert.False(presents.IsDue);

            scene.Time.Advance(TimeSpan.FromHours(12));
            scene.Meters.Step();
            Assert.NotNull(scene.Store.Saved.DailyParcelAt);
        }

        Assert.All(hours, each => Assert.InRange(each, 0, 6));
        Assert.True(hours.Distinct().Count() > 1);
    }

    [Fact]
    public void AParcelYouDidNotGetWaitsForTheNextDay()
    {
        MeterScene scene = new();
        _ = NewSchedule(scene);

        scene.CloseFor(TimeSpan.FromDays(1));

        Assert.True(NewSchedule(scene).IsDue);
    }

    private static PresentSchedule WithoutTodaysParcel(MeterScene scene)
    {
        scene.Store.Save(scene.Store.Saved with { DailyParcelTakenOn = new DateOnly(2026, 12, 24) });
        return NewSchedule(scene);
    }

    private static PresentSchedule NewSchedule(MeterScene scene, int seed = 1)
    {
        return new PresentSchedule(scene.Meters, scene.Store, scene.Time, scene.Settings, new Random(seed));
    }
}
