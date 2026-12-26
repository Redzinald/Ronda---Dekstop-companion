using Core.Animation;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Animation;

public class TickScheduleTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(31.25);

    private readonly FakeTimeProvider _time = new();
    private readonly TickSchedule _schedule;

    public TickScheduleTests()
    {
        _schedule = new TickSchedule(_time, new RondaSettings());
    }

    private TimeSpan WaitNow()
    {
        Assert.False(_schedule.TryTakeTick(out TimeSpan wait));
        return wait;
    }

    [Fact]
    public void WaitsOneTickAfterStarting()
    {
        _time.Advance(TimeSpan.FromMilliseconds(20));

        Assert.Equal(TimeSpan.FromMilliseconds(11.25), WaitNow());
    }

    [Fact]
    public void TakesATickWhenItIsDue()
    {
        _time.Advance(Tick);

        Assert.True(_schedule.TryTakeTick(out _));
        Assert.Equal(Tick, WaitNow());
    }

    [Fact]
    public void KeepsAnEvenBeatWhenATickIsTakenLate()
    {
        _time.Advance(TimeSpan.FromMilliseconds(35));
        Assert.True(_schedule.TryTakeTick(out _));

        Assert.Equal(TimeSpan.FromMilliseconds(27.5), WaitNow());
    }

    [Fact]
    public void DoesNotDriftOverManyTicks()
    {
        TimeSpan elapsed = TimeSpan.Zero;
        for (int i = 0; i < 1000; i++)
        {
            TimeSpan step = WaitNow() + TimeSpan.FromMilliseconds(i % 3);
            _time.Advance(step);
            elapsed += step;
            Assert.True(_schedule.TryTakeTick(out _));
        }

        Assert.Equal((Tick * 1001) - elapsed, WaitNow());
    }

    [Fact]
    public void SkipsMissedTicksInsteadOfRushingToCatchUp()
    {
        _time.Advance(TimeSpan.FromSeconds(5));

        Assert.True(_schedule.TryTakeTick(out _));
        Assert.Equal(Tick, WaitNow());
    }

    [Fact]
    public void StartsTheBeatAgainWhenRestarted()
    {
        _time.Advance(TimeSpan.FromMilliseconds(20));

        _schedule.Restart();

        Assert.Equal(Tick, WaitNow());
    }
}
