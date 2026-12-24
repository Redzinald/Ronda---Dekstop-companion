using System.Text.Json;
using System.Text.Json.Serialization;

namespace App.Services;

public static class JsonFile
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Ronda");

    public static T Read<T>(string name)
        where T : new()
    {
        string file = Path.Combine(Folder, name);
        if (!File.Exists(file))
        {
            return new T();
        }

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(file), JsonOptions) ?? new T();
        }
        catch (JsonException)
        {
            return new T();
        }
    }

    public static void Write<T>(string name, T value)
    {
        Directory.CreateDirectory(Folder);
        string file = Path.Combine(Folder, name);
        string written = file + ".new";
        File.WriteAllText(written, JsonSerializer.Serialize(value, JsonOptions));
        File.Move(written, file, overwrite: true);
    }
}
