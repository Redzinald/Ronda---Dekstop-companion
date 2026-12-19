using Core.Energy;
using Core.Settings;

namespace Tests.Settings;

public class CurrentUserSettingsTests
{
    [Fact]
    public void StartsWithWhatWasSaved()
    {
        CurrentUserSettings user = new(new FakeSettingsStore(new UserSettings { Energy = EnergyLevel.Low, IsMuted = true }));

        Assert.Equal(EnergyLevel.Low, user.Value.Energy);
        Assert.True(user.Value.IsMuted);
    }

    [Fact]
    public void SavesAChange()
    {
        FakeSettingsStore store = new();
        CurrentUserSettings user = new(store);

        user.Change(user.Value with { Energy = EnergyLevel.Strong });

        Assert.Equal(EnergyLevel.Strong, user.Value.Energy);
        Assert.Equal(EnergyLevel.Strong, store.Saved.Energy);
    }

    [Fact]
    public void DoesNotSaveWhenNothingChanged()
    {
        FakeSettingsStore store = new();
        CurrentUserSettings user = new(store);

        user.Change(user.Value with { });

        Assert.Equal(0, store.Saves);
    }

    [Fact]
    public void TellsWhenSomethingChanged()
    {
        CurrentUserSettings user = new(new FakeSettingsStore());
        int changes = 0;
        user.Changed += () => changes++;

        user.Change(user.Value with { Volume = 70 });
        user.Change(user.Value with { Volume = 70 });

        Assert.Equal(1, changes);
    }

    [Fact]
    public void DefaultsMatchTheMenuSpec()
    {
        UserSettings defaults = new();

        Assert.Equal(50, defaults.Volume);
        Assert.False(defaults.IsMuted);
        Assert.True(defaults.StartsWithWindows);
    }
}
