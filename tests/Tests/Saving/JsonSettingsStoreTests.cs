using Core.Saving;
using Core.Settings;

namespace Tests.Saving;

public sealed class JsonSettingsStoreTests : IDisposable
{
    private const string SettingsFile = "settings.json";
    private const string LouderAndNoAutostart = "{ \"volume\": 80, \"startsWithWindows\": false }";

    private readonly TempSaveFolder _folder = new();

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Fact]
    public void ReadsWhatWasSaved()
    {
        CurrentUserSettings user = new(_folder.OpenSettings());

        user.Change(user.Value with { Volume = 30, WalksAround = false });

        UserSettings saved = _folder.OpenSettings().Load();
        Assert.Equal((30, false), (saved.Volume, saved.WalksAround));
    }

    [Fact]
    public void KeepsUnreadableSettingsAside()
    {
        const string FromANewerBuild = "{ \"energy\": \"Endless\" }";
        _folder.Write(SettingsFile, FromANewerBuild);

        CurrentUserSettings user = new(_folder.OpenSettings());
        user.Change(user.Value with { Volume = 30 });

        Assert.Equal(FromANewerBuild, _folder.Read("settings.json.unreadable-1"));
    }

    [Fact]
    public void ASliderMovedWhileTheFileIsLockedIsSavedLater()
    {
        _folder.Write(SettingsFile, LouderAndNoAutostart);
        JsonSettingsStore store = _folder.OpenSettings();
        CurrentUserSettings user = new(store);
        using (_folder.Lock(SettingsFile))
        {
            user.Change(user.Value with { Volume = 70 });
            user.Change(user.Value with { Volume = 60 });
        }

        store.SaveUnsaved();

        UserSettings saved = _folder.OpenSettings().Load();
        Assert.Equal((60, false), (saved.Volume, saved.StartsWithWindows));
    }

    [Fact]
    public void SettingsLockedAtTheStartAreNotReplacedByDefaults()
    {
        _folder.Write(SettingsFile, LouderAndNoAutostart);
        CurrentUserSettings user;
        using (_folder.Lock(SettingsFile))
        {
            user = new CurrentUserSettings(_folder.OpenSettings());
        }

        user.Change(user.Value with { Volume = 10 });

        Assert.Equal(LouderAndNoAutostart, _folder.Read(SettingsFile));
    }
}
