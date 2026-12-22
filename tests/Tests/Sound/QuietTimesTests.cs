using Core.Hiding;
using Core.Settings;
using Core.Sound;

using Microsoft.Extensions.Time.Testing;

using Tests.Hiding;
using Tests.Settings;

namespace Tests.Sound;

public class QuietTimesTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly CurrentUserSettings _user = new(new FakeSettingsStore());
    private readonly FakeForegroundApp _foreground = new();
    private readonly FakeMicrophone _microphone = new();
    private readonly QuietTimes _quiet;

    public QuietTimesTests()
    {
        RondaSettings settings = new();
        _quiet = new QuietTimes(_user, new FullscreenFinder(_foreground, settings, _time), _microphone, settings, _time);
    }

    [Fact]
    public void IsNotQuietWhenNothingIsGoingOn()
    {
        Assert.False(_quiet.IsQuiet);
    }

    [Fact]
    public void IsQuietWhileAFullscreenAppIsInFront()
    {
        _foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);

        Assert.True(_quiet.IsQuiet);
    }

    [Fact]
    public void IsQuietDuringACall()
    {
        _microphone.IsInUse = true;

        Assert.True(_quiet.IsQuiet);
    }

    [Fact]
    public void IgnoresFullscreenAppsWhenThatSettingIsOff()
    {
        _user.Change(_user.Value with { QuietInFullscreen = false });
        _foreground.PlayFullscreen(FakeForegroundApp.MainMonitor);

        Assert.False(_quiet.IsQuiet);
        Assert.Equal(0, _foreground.Asked);
    }

    [Fact]
    public void IgnoresCallsWhenThatSettingIsOff()
    {
        _user.Change(_user.Value with { QuietDuringCalls = false });
        _microphone.IsInUse = true;

        Assert.False(_quiet.IsQuiet);
        Assert.Equal(0, _microphone.Asked);
    }

    [Fact]
    public void AsksWindowsAgainOnlyAfterTwoSeconds()
    {
        Assert.False(_quiet.IsQuiet);
        _microphone.IsInUse = true;

        _time.Advance(TimeSpan.FromSeconds(1.9));
        Assert.False(_quiet.IsQuiet);
        Assert.Equal(1, _microphone.Asked);

        _time.Advance(TimeSpan.FromSeconds(0.1));
        Assert.True(_quiet.IsQuiet);
        Assert.Equal(2, _microphone.Asked);
    }
}
