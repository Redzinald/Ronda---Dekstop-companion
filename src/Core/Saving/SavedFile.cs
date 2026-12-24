using System.Text.Json;
using System.Text.Json.Serialization;

using Core.Settings;

namespace Core.Saving;

public class SavedFile<T>(SaveFolder folder, string name, RondaSettings settings)
    where T : class, new()
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _file = Path.Combine(folder.Path, name);
    private readonly string _newFile = Path.Combine(folder.Path, name + ".new");
    private readonly string _previousFile = Path.Combine(folder.Path, name + ".previous");
    private T? _latest;
    private bool _canSave;
    private bool _isUnsaved;

    public T Load()
    {
        return _latest ??= LoadAtStart();
    }

    public void Save(T value)
    {
        _ = Load();
        _latest = value;
        _isUnsaved = true;
        SaveUnsaved();
    }

    public void SaveUnsaved()
    {
        if (_isUnsaved && _canSave)
        {
            _isUnsaved = !TryWithFiles(Write);
        }
    }

    private T LoadAtStart()
    {
        T? saved = null;
        bool wasRead = SpinWait.SpinUntil(
            () => TryWithFiles(() => saved = ReadOrKeepAside(_file) ?? ReadOrKeepAside(_previousFile)),
            settings.SaveFileWaitAtStart);
        if (!wasRead)
        {
            _ = TryWithFiles(() => saved = ReadOrKeepAside(_previousFile));
        }

        _canSave = wasRead && !folder.IsReadOnly;
        return saved ?? new T();
    }

    private T? ReadOrKeepAside(string file)
    {
        try
        {
            if (JsonSerializer.Deserialize<T>(File.ReadAllText(file), JsonOptions) is { } saved)
            {
                return saved;
            }
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (JsonException)
        {
        }

        if (!folder.IsReadOnly)
        {
            KeepAside(file);
        }

        return null;
    }

    private void Write()
    {
        _ = Directory.CreateDirectory(folder.Path);
        File.WriteAllText(_newFile, JsonSerializer.Serialize(_latest, JsonOptions));
        if (File.Exists(_file))
        {
            File.Move(_file, _previousFile, overwrite: true);
        }

        File.Move(_newFile, _file);
    }

    private static void KeepAside(string file)
    {
        int number = 1;
        while (File.Exists($"{file}.unreadable-{number}"))
        {
            number++;
        }

        File.Move(file, $"{file}.unreadable-{number}");
    }

    private static bool TryWithFiles(Action work)
    {
        try
        {
            work();
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
