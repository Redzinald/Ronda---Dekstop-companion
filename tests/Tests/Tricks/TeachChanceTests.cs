using Core.Feeding;
using Core.Hiding;
using Core.Pet;
using Core.Settings;
using Core.Stats;
using Core.Tricks;

using Tests.Hiding;
using Tests.Pet;
using Tests.Play;
using Tests.Rest;

namespace Tests.Tricks;

public class TeachChanceTests
{
    private const int DaysToGrow = 20;

    [Theory]
    [InlineData(100, 80)]
    [InlineData(50, 58)]
    [InlineData(0, 35)]
    public void AGrownDogsChanceFollowsTheAverageOfHisBondMoodAndFood(int care, int percent)
    {
        Assert.Equal(percent, ChanceAt(new RondaSettings(), bond: care, mood: care, food: care));
    }

    [Fact]
    public void EachOfTheThreeCountsTheSame()
    {
        Assert.Equal(50, ChanceAt(new RondaSettings(), bond: 100, mood: 0, food: 0));
        Assert.Equal(50, ChanceAt(new RondaSettings(), bond: 0, mood: 100, food: 0));
        Assert.Equal(50, ChanceAt(new RondaSettings(), bond: 0, mood: 0, food: 100));
    }

    [Theory]
    [InlineData(0, 55)]
    [InlineData(10, 45)]
    [InlineData(20, 35)]
    [InlineData(200, 35)]
    [InlineData(-3, 55)]
    public void AYoungDogLearnsMoreEasilyUntilHeIsGrown(int daysHere, int percent)
    {
        Assert.Equal(percent, ChanceAt(new RondaSettings { DaysToGrow = DaysToGrow }, bond: 0, mood: 0, food: 0, daysHere));
    }

    [Fact]
    public void StaysWithinItsLimits()
    {
        Assert.Equal(95, ChanceAt(new RondaSettings { DaysToGrow = DaysToGrow }, bond: 100, mood: 100, food: 100));
        Assert.Equal(5, ChanceAt(new RondaSettings { TeachChanceBase = 0 }, bond: 0, mood: 0, food: 0));
    }

    [Theory]
    [InlineData(1, 45)]
    [InlineData(3, 65)]
    [InlineData(50, 95)]
    public void EachFailedTryRaisesTheChanceOfThatTrickOnly(int failedTries, int percent)
    {
        Dictionary<Trick, int> failed = new() { [Trick.Spin] = failedTries };

        Assert.Equal(percent, ChanceAt(new RondaSettings(), bond: 0, mood: 0, food: 0, failedTries: failed));
        Assert.Equal(35, ChanceAt(new RondaSettings(), bond: 0, mood: 0, food: 0, failedTries: failed, trick: Trick.Kiss));
    }

    private static int ChanceAt(RondaSettings settings, double bond, double mood, double food, int daysHere = 0, IReadOnlyDictionary<Trick, int>? failedTries = null, Trick trick = Trick.Spin)
    {
        FetchScene scene = new(Core.Animation.ClipNames.CatchLow);
        DateOnly today = DateOnly.FromDateTime(scene.Time.GetLocalNow().DateTime);
        FakePetMemoryStore store = new(new PetMemory
        {
            FailedTries = failedTries ?? new Dictionary<Trick, int>(),
            Meters = new MeterMemory { At = scene.Time.GetUtcNow(), CameOn = today.AddDays(-daysHere), LastCaredForOn = today },
        });
        Hunger hunger = new(store, scene.Time, settings);
        if (food > 0)
        {
            hunger.Ate();
            hunger.UseFood(100 - food);
        }

        FullscreenHiding hiding = new(new FullscreenFinder(new FakeForegroundApp(), settings, scene.Time), scene.Pet, scene.Menu);
        Meters meters = new(store, hunger, scene.Pet, new FakeIdleMonitor(scene.Time), hiding, scene.Time, settings);
        meters.SetForDebugging(energy: 100, mood, bond);
        return new TeachChance(new CurrentStats(meters, hunger, scene.Time, settings), new KnownTricks(store), settings).PercentFor(trick);
    }
}
