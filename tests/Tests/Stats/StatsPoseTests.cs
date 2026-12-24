using Core.Animation;
using Core.Settings;
using Core.Stats;

namespace Tests.Stats;

public class StatsPoseTests
{
    private static readonly DateOnly Christmas = new(2026, 12, 24);
    private readonly RondaSettings _settings = new();

    [Theory]
    [InlineData(100, ClipNames.PuppyIdleLoop)]
    [InlineData(20, ClipNames.PuppyIdleLoop)]
    [InlineData(19, ClipNames.PuppyTiredLoop)]
    public void APuppyIsTiredBelowTwentyEnergy(int energy, string clip)
    {
        Assert.Equal(clip, StatsPose.ClipFor(StatsWith(energy, grownOn: Christmas.AddDays(19)), _settings));
    }

    [Fact]
    public void StandsAsUsualOnceHeIsGrown()
    {
        Assert.Equal(ClipNames.IdleLoop, StatsPose.ClipFor(StatsWith(energy: 10, grownOn: Christmas), _settings));
    }

    [Fact]
    public void CountsTheDaysUntilAPuppyIsGrown()
    {
        DogStats puppy = StatsWith(energy: 100, grownOn: Christmas.AddDays(19));

        Assert.False(puppy.IsGrown);
        Assert.False(puppy.CameGrown);
        Assert.Equal(19, puppy.DaysUntilGrown);
        Assert.Equal(8, puppy.DaysTogether);
    }

    private static DogStats StatsWith(int energy, DateOnly grownOn)
    {
        return new DogStats
        {
            Today = Christmas,
            CameOn = Christmas.AddDays(-7),
            GrownOn = grownOn,
            Food = 60,
            HungryAt = new TimeOnly(18, 40),
            Energy = energy,
            AsleepUntil = null,
            Mood = 80,
            Bond = 28,
            LastCare = null,
            LastCareAt = null,
        };
    }
}
