using Core.Interfaces;

namespace Core.Settings;

public class CurrentUserSettings(ISettingsStore store)
{
    public event Action? Changed;

    public UserSettings Value { get; private set; } = store.Load();

    public void Change(UserSettings settings)
    {
        if (settings != Value)
        {
            Value = settings;
            store.Save(settings);
            Changed?.Invoke();
        }
    }
}
