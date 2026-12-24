using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace App.Services;

public static class AssetFiles
{
    public static Stream Open(string path)
    {
        return AssetLoader.Open(new Uri($"avares://Ronda/Assets/{path}"));
    }

    public static Bitmap OpenBitmap(string path)
    {
        using Stream stream = Open(path);
        return new Bitmap(stream);
    }

    public static string ReadText(string path)
    {
        using Stream stream = Open(path);
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    public static byte[] ReadBytes(string path)
    {
        using Stream stream = Open(path);
        using MemoryStream copy = new();
        stream.CopyTo(copy);
        return copy.ToArray();
    }
}
