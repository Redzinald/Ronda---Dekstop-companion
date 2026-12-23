using Avalonia.Media.Imaging;

using App.Extensions;

using Core.Clothes;

namespace App.Services;

public class ClothesLoader(ClothesOverlays overlays)
{
    private readonly Dictionary<(string File, ClothesColour Colour), Bitmap> _pictures = [];
    private readonly Dictionary<string, PictureShape> _shapes = [];

    public Bitmap PictureOf(string file, ClothesItem item)
    {
        if (!_pictures.TryGetValue((file, item.Colour), out Bitmap? picture))
        {
            Bitmap drawn = Load(file);
            IReadOnlyDictionary<int, int> swap = overlays.ColourSwapOf(item);
            picture = swap.Count == 0 ? drawn : drawn.WithColours(swap);
            _pictures[(file, item.Colour)] = picture;
        }

        return picture;
    }

    public PictureShape ShapeOf(string file)
    {
        if (!_shapes.TryGetValue(file, out PictureShape? shape))
        {
            using Bitmap picture = Load(file);
            shape = new PictureShape(picture.PixelSize.Width, picture.ToSolidPixels());
            _shapes[file] = shape;
        }

        return shape;
    }

    private static Bitmap Load(string file)
    {
        using Stream stream = AssetFiles.Open($"Sprites/{file}");
        return new Bitmap(stream);
    }
}
