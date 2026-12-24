using Core.Chance;

namespace Tests.Chance;

public class RandomExtensionsTests
{
    private static readonly KeyValuePair<string, int>[] Weights = [new("often", 3), new("never", 0), new("once", 1)];

    [Theory]
    [InlineData(0, "often")]
    [InlineData(2, "often")]
    [InlineData(3, "once")]
    public void PicksByWeight(int roll, string expected)
    {
        Assert.Equal(expected, new Rolls(roll, 0).PickWeighted(Weights, "otherwise"));
    }

    [Fact]
    public void PicksTheFallbackWhenNothingHasWeight()
    {
        Assert.Equal("otherwise", new Rolls(0, 0).PickWeighted([], "otherwise"));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(0.5, 15)]
    public void PicksATimeBetweenTheTwo(double share, double seconds)
    {
        Assert.Equal(TimeSpan.FromSeconds(seconds), new Rolls(0, share).Between(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(20)));
    }

    private sealed class Rolls(int roll, double share) : Random
    {
        public override int Next(int maxValue) => roll;

        public override double NextDouble() => share;
    }
}
