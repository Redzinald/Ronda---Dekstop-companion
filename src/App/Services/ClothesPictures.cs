using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

using Core.Clothes;

namespace App.Services;

public class ClothesPictures
{
    private const int PictureWidth = 56;
    private const int PictureHeight = 51;

    private readonly Dictionary<ClothesItem, IImage> _pieces = Cut(
        "clothes_tiles",
        ClothesCatalog.Pieces.SelectMany(info => info.Colours.Select(colour => new ClothesItem(info.Piece, colour))));

    private readonly Dictionary<CostumeName, IImage> _costumes = Cut(
        "costume_tiles",
        ClothesCatalog.Costumes.Select(costume => costume.Name));

    public IImage Of(ClothesItem item)
    {
        return _pieces[item];
    }

    public IImage Of(CostumeName costume)
    {
        return _costumes[costume];
    }

    private static Dictionary<T, IImage> Cut<T>(string file, IEnumerable<T> inStripOrder)
        where T : notnull
    {
        using Stream stream = AssetFiles.Open($"Menu/{file}.png");
        Bitmap strip = new(stream);
        return inStripOrder
            .Select((key, index) => (key, index))
            .ToDictionary(
                entry => entry.key,
                entry => (IImage)new CroppedBitmap { Source = strip, SourceRect = new PixelRect(entry.index * PictureWidth, 0, PictureWidth, PictureHeight) });
    }
}
