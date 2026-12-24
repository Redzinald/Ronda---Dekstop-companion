using Core.Saving;
using Core.Settings;

namespace Tests.Saving;

public sealed class TempSaveFolder : IDisposable
{
    private readonly RondaSettings _settings = new() { SaveFileWaitAtStart = TimeSpan.Zero };

    public TempSaveFolder()
    {
        _ = Directory.CreateDirectory(Path);
    }

    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"ronda-tests-{Guid.NewGuid():N}");

    public string[] Files => Directory.GetFiles(Path).Select(file => System.IO.Path.GetFileName(file)).Order().ToArray();

    public JsonPetMemoryStore OpenPet(TimeSpan wait = default, bool isReadOnly = false)
    {
        return new JsonPetMemoryStore(new SaveFolder(Path, isReadOnly), _settings with { SaveFileWaitAtStart = wait });
    }

    public JsonSettingsStore OpenSettings()
    {
        return new JsonSettingsStore(new SaveFolder(Path), _settings);
    }

    public string Read(string name)
    {
        return File.ReadAllText(FileAt(name));
    }

    public void Write(string name, string text)
    {
        File.WriteAllText(FileAt(name), text);
    }

    public FileStream Lock(string name)
    {
        return new FileStream(FileAt(name), FileMode.Open, FileAccess.Read, FileShare.None);
    }

    public string FileAt(string name)
    {
        return System.IO.Path.Combine(Path, name);
    }

    public void Dispose()
    {
        Directory.Delete(Path, recursive: true);
    }
}
