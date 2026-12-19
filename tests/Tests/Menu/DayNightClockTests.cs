using Core.Menu;
using Core.Settings;

using Microsoft.Extensions.Time.Testing;

namespace Tests.Menu;

public class DayNightClockTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly DayNightClock _clock;

    public DayNightClockTests()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("Vilnius winter", TimeSpan.FromHours(2), "Vilnius winter", "Vilnius winter"));
        _clock = new DayNightClock(_time, new RondaSettings());
    }

    private void SetLocalTime(int hour, int minute)
    {
        _time.SetUtcNow(new DateTimeOffset(2026, 12, 17, hour, minute, 0, TimeSpan.FromHours(2)).ToUniversalTime());
    }

    [Theory]
    [InlineData(7, 0, DayOrNight.Day)]
    [InlineData(12, 0, DayOrNight.Day)]
    [InlineData(19, 59, DayOrNight.Day)]
    [InlineData(20, 0, DayOrNight.Night)]
    [InlineData(23, 59, DayOrNight.Night)]
    [InlineData(0, 0, DayOrNight.Night)]
    [InlineData(6, 59, DayOrNight.Night)]
    public void IsNightFrom8PmTo7AmLocalTime(int hour, int minute, DayOrNight expected)
    {
        SetLocalTime(hour, minute);

        Assert.Equal(expected, _clock.Now());
    }

    [Fact]
    public void CanBeForcedWhileDeveloping()
    {
        SetLocalTime(12, 0);

        _clock.Forced = DayOrNight.Night;
        Assert.Equal(DayOrNight.Night, _clock.Now());

        _clock.Forced = null;
        Assert.Equal(DayOrNight.Day, _clock.Now());
    }

    [Fact]
    public void TellsWhenItIsForced()
    {
        int changes = 0;
        _clock.ForcedChanged += () => changes++;

        _clock.Forced = DayOrNight.Day;

        Assert.Equal(1, changes);
    }

    [Theory]
    [InlineData(12, DayOrNight.Night)]
    [InlineData(22, DayOrNight.Day)]
    public void SwitchesToTheOtherLook(int hour, DayOrNight expected)
    {
        SetLocalTime(hour, 0);

        _clock.SwitchLook();

        Assert.Equal(expected, _clock.Now());
    }

    [Fact]
    public void SwitchesBackOnTheSecondPress()
    {
        SetLocalTime(12, 0);

        _clock.SwitchLook();
        _clock.SwitchLook();

        Assert.Equal(DayOrNight.Day, _clock.Now());
    }
}
