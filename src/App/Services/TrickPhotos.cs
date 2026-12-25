using Avalonia.Media;
using Avalonia.Media.Imaging;

using App.Extensions;

using Core.Tricks;

namespace App.Services;

public class TrickPhotos
{
    private const int PhotoWidth = 84;
    private const int PhotoHeight = 56;

    private readonly Dictionary<Trick, IImage> _photos = Cut([Trick.GivePaw, Trick.Spin, Trick.RollOver, Trick.HighFive, Trick.Backflip, Trick.Kiss]);

    public IImage Of(Trick trick)
    {
        return _photos[trick];
    }

    private static Dictionary<Trick, IImage> Cut(Trick[] inStripOrder)
    {
        Bitmap strip = AssetFiles.OpenBitmap("Menu/trick_photos.png");
        return inStripOrder
            .Select((trick, index) => (trick, index))
            .ToDictionary(
                entry => entry.trick,
                entry => (IImage)strip.FrameInRows(entry.index, strip.PixelSize.Width / PhotoWidth, PhotoWidth, PhotoHeight));
    }
}
