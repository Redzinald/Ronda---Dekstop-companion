using Core.Interfaces;
using Core.Settings;

namespace Tests.Settings;

public class FakeSettingsStore(UserSettings? saved = null) : ISettingsStore
{
    public UserSettings Saved { get; private set; } = saved ?? new UserSettings();

    public int Saves { get; private set; }

    public UserSettings Load()
    {
        return Saved;
    }

    public void Save(UserSettings settings)
    {
        Saved = settings;
        Saves++;
    }

    public void SaveUnsaved()
    {
    }
}
