using Core.Interfaces;
using Core.Settings;

namespace Core.Saving;

public class JsonSettingsStore(SaveFolder folder, RondaSettings settings) : SavedFile<UserSettings>(folder, "settings.json", settings), ISettingsStore;
