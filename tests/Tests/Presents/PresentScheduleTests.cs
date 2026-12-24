using Core.Pet;
using Core.Presents;

using Tests.BoneFetch;
using Tests.Pet;

namespace Tests.Presents;

public class PresentScheduleTests
{
    [Fact]
    public void PlansNothingBelowBond50()
    {
        BoneScene scene = new();
        scene.Meters.SetForDebugging(energy: 100, mood: 100, bond: 49);

        Assert.Null(scene.Store.Saved.NextPresentAt);
        Assert.False(scene.Presents.IsDue);
    }

    [Fact]
    public void PlansTheFirstOneFor5To9DaysAfterReachingBond50()
    {
        List<double> days = [];
        for (int seed = 1; seed <= 20; seed++)
        {
            BoneScene scene = new(seed: seed);
            scene.Meters.SetForDebugging(energy: 100, mood: 100, bond: 50);
            days.Add((scene.Store.Saved.NextPresentAt!.Value - scene.Time.GetUtcNow()).TotalDays);
            Assert.False(scene.Presents.IsDue);
        }

        Assert.All(days, each => Assert.InRange(each, 5, 9));
        Assert.True(days.Distinct().Count() > 1);
    }

    [Fact]
    public void KeepsTheSavedDateAcrossALaunchAndIsDueFromThen()
    {
        BoneScene scene = new();
        DateTimeOffset planned = scene.Time.GetUtcNow() + TimeSpan.FromHours(1);
        FakePetMemoryStore store = new(new PetMemory { NextPresentAt = planned });
        scene.Meters.SetForDebugging(energy: 100, mood: 100, bond: 60);

        PresentSchedule schedule = new(scene.Meters, store, scene.Time, scene.Settings, new Random(1));
        Assert.False(schedule.IsDue);
        Assert.Equal(planned, store.Saved.NextPresentAt);

        scene.Time.Advance(TimeSpan.FromHours(1));
        Assert.True(schedule.IsDue);
    }

    [Fact]
    public void PlansTheNextOneWhenAPresentIsTaken()
    {
        BoneScene scene = new();
        scene.Meters.SetForDebugging(energy: 100, mood: 100, bond: 60);
        scene.Presents.MakeDue();
        scene.RunUntil(PetState.WithBone);
        scene.RunUntil(Core.Animation.ClipNames.BallHoldLoop);
        Assert.True(scene.Presents.IsDue);

        scene.ClickOnTheBone();

        Assert.False(scene.Presents.IsDue);
        Assert.InRange((scene.Store.Saved.NextPresentAt!.Value - scene.Time.GetUtcNow()).TotalDays, 5, 9);
    }
}
