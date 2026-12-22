using Core.Interfaces;
using Core.Settings;

namespace App.Services;

public class JsonSettingsStore : ISettingsStore
{
    private const string FileName = "settings.json";

    public UserSettings Load()
    {
        return JsonFile.Read<UserSettings>(FileName);
    }

    public void Save(UserSettings settings)
    {
        JsonFile.Write(FileName, settings);
    }
}
