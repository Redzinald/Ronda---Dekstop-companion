namespace App.Services;

public class SoundLoader
{
    private readonly Dictionary<string, byte[]> _sounds = [];

    public byte[] BytesOf(string file)
    {
        if (!_sounds.TryGetValue(file, out byte[]? bytes))
        {
            bytes = AssetFiles.ReadBytes($"Sounds/{file}");
            _sounds[file] = bytes;
        }

        return bytes;
    }
}
