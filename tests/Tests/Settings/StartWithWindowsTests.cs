using Core.Settings;

namespace Tests.Settings;

public class StartWithWindowsTests
{
    private readonly FakeAutostart _autostart = new();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AppliesTheSavedChoice(bool saved)
    {
        StartWithWindows startWithWindows = new(new CurrentUserSettings(new FakeSettingsStore(new UserSettings { StartsWithWindows = saved })), _autostart);

        startWithWindows.Apply();

        Assert.Equal(saved, _autostart.IsOn);
    }

    [Fact]
    public void SavesAndAppliesAChange()
    {
        FakeSettingsStore store = new();
        StartWithWindows startWithWindows = new(new CurrentUserSettings(store), _autostart);

        startWithWindows.Change(false);
        Assert.False(store.Saved.StartsWithWindows);
        Assert.False(_autostart.IsOn);

        startWithWindows.Change(true);
        Assert.True(store.Saved.StartsWithWindows);
        Assert.True(_autostart.IsOn);
    }
}
