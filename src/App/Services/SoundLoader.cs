using Avalonia.Platform;

namespace App.Services;

public class SoundLoader
{
    private readonly Dictionary<string, byte[]> _sounds = [];

    public static string ReadSoundData()
    {
        using Stream stream = AssetLoader.Open(new Uri("avares://Ronda/Assets/Sounds/sounds.json"));
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    public byte[] BytesOf(string file)
    {
        if (!_sounds.TryGetValue(file, out byte[]? bytes))
        {
            using Stream stream = AssetLoader.Open(new Uri($"avares://Ronda/Assets/Sounds/{file}"));
            using MemoryStream copy = new();
            stream.CopyTo(copy);
            bytes = copy.ToArray();
            _sounds[file] = bytes;
        }

        return bytes;
    }
}
