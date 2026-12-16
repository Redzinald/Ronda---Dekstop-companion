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
}
