using Avalonia.Media.Imaging;

using App.Extensions;

namespace App.Services;

public class MenuIcons
{
    public Bitmap GreyFeed { get; } = Grey("icon_feed");

    private static WriteableBitmap Grey(string name)
    {
        using Stream stream = AssetFiles.Open($"Menu/{name}.png");
        using Bitmap picture = new(stream);
        return picture.ToGreyscale();
    }
}
