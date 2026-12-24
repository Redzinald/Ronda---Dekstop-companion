using Avalonia.Media.Imaging;

using App.Extensions;

namespace App.Services;

public class MenuIcons
{
    public Bitmap GreyFeed { get; } = Grey("icon_feed");

    public Bitmap GreyPlay { get; } = Grey("icon_play");

    public Bitmap GreyPet { get; } = Grey("icon_pet");

    public Bitmap GreyRest { get; } = Grey("icon_rest");

    private static WriteableBitmap Grey(string name)
    {
        using Stream stream = AssetFiles.Open($"Menu/{name}.png");
        using Bitmap picture = new(stream);
        return picture.ToGreyscale();
    }
}
