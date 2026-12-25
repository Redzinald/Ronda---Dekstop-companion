using Avalonia.Media.Imaging;

using Core.Clothes;
using Core.Tricks;

namespace App.Services;

public class KissPictures(ClothesLoader clothes, CoatChoice coat)
{
    private const string BlueDog = "kiss/dog.png";
    private const string SilverDog = "kiss/dog_silver.png";

    private readonly Dictionary<string, Bitmap> _pictures = [];

    public Bitmap Of(KissPicture picture)
    {
        if (picture.Item is not null)
        {
            return clothes.PictureOf(picture.File, picture.Item);
        }

        string file = picture.File == BlueDog && coat.Coat == Coat.Silver ? SilverDog : picture.File;
        if (!_pictures.TryGetValue(file, out Bitmap? bitmap))
        {
            bitmap = AssetFiles.OpenBitmap($"Sprites/{file}");
            _pictures[file] = bitmap;
        }

        return bitmap;
    }
}
