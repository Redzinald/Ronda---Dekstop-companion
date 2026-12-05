using System.Runtime.InteropServices;

using Avalonia.Media.Imaging;
using Avalonia.Platform;

using Core.Pet;

namespace App.Services;

public class SpriteLoader
{
    private const int BytesPerPixel = 4;
    private const int AlphaByte = 3;

    private readonly Dictionary<string, Bitmap> _images = [];
    private readonly Dictionary<string, BodyShape> _shapes = [];

    public Bitmap ImageOf(string clip)
    {
        if (!_images.TryGetValue(clip, out Bitmap? image))
        {
            using Stream stream = AssetLoader.Open(new Uri($"avares://Ronda/Assets/Sprites/{clip}.png"));
            image = new Bitmap(stream);
            _images[clip] = image;
        }

        return image;
    }

    public BodyShape ShapeOf(string clip)
    {
        if (!_shapes.TryGetValue(clip, out BodyShape? shape))
        {
            shape = ReadShape(ImageOf(clip));
            _shapes[clip] = shape;
        }

        return shape;
    }

    private static BodyShape ReadShape(Bitmap bitmap)
    {
        using WriteableBitmap copy = new(bitmap.PixelSize, bitmap.Dpi, PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using ILockedFramebuffer buffer = copy.Lock();
        bitmap.CopyPixels(buffer);

        byte[] pixels = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, pixels, 0, pixels.Length);

        int frameSize = bitmap.PixelSize.Height;
        bool[] solid = new bool[frameSize * frameSize];
        for (int y = 0; y < frameSize; y++)
        {
            for (int x = 0; x < frameSize; x++)
            {
                solid[(y * frameSize) + x] = pixels[(y * buffer.RowBytes) + (x * BytesPerPixel) + AlphaByte] > 0;
            }
        }

        return new BodyShape(frameSize, solid);
    }
}
