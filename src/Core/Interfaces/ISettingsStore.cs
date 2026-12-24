using Core.Settings;

namespace Core.Interfaces;

public interface ISettingsStore
{
    UserSettings Load();

    void Save(UserSettings settings);

    void SaveUnsaved();
}
