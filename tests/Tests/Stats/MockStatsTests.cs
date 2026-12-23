using Core.Animation;
using Core.Settings;
using Core.Stats;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Stats;

public class MockStatsTests
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 23, 15, 0, 0, TimeSpan.Zero));
    private readonly RondaSettings _settings = new();
    private readonly MockStats _mock;

    public MockStatsTests()
    {
        _mock = new MockStats(_time);
    }

    [Fact]
    public void StartsWithAPuppyOnDayEight()
    {
        DogStats stats = _mock.Current;

        Assert.False(stats.IsGrown);
        Assert.Equal(8, stats.DaysTogether);
        Assert.Equal(19, stats.DaysUntilGrown);
        Assert.Equal(new DateOnly(2026, 12, 16), stats.CameOn);
        Assert.Equal(new DateOnly(2027, 1, 11), stats.GrownOn);
        Assert.Equal(ClipNames.PuppyIdleLoop, StatsPose.ClipFor(stats, _settings));
    }

    [Fact]
    public void ThenShowsAHungryTiredPuppy()
    {
        _mock.ShowNext();

        Assert.True(_mock.Current.IsHungry);
        Assert.Equal(ClipNames.PuppyTiredLoop, StatsPose.ClipFor(_mock.Current, _settings));
    }

    [Fact]
    public void ThenShowsHimGrownUpAndStartsOver()
    {
        DogStats first = _mock.Current;
        _mock.ShowNext();
        _mock.ShowNext();

        Assert.True(_mock.Current.IsGrown);
        Assert.Equal(27, _mock.Current.DaysTogether);
        Assert.Equal(0, _mock.Current.DaysUntilGrown);
        Assert.Equal(ClipNames.IdleLoop, StatsPose.ClipFor(_mock.Current, _settings));

        _mock.ShowNext();
        Assert.Equal(first, _mock.Current);
    }

    [Fact]
    public void TellsWhenTheNumbersChange()
    {
        int changes = 0;
        _mock.Changed += () => changes++;

        _mock.ShowNext();

        Assert.Equal(1, changes);
    }
}
