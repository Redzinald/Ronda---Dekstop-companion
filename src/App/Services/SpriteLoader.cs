using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using Core.Pet;

namespace App.Services;

public class SpriteLoader
{
    private const int BytesPerPixel = 4;
    private const int AlphaByte = 3;

    private readonly Dictionary<string, Bitmap> _strips = [];
    private readonly Dictionary<(string Clip, int Frame), IImage> _frames = [];
    private readonly Dictionary<string, BodyShape[]> _shapes = [];

    public IImage FrameOf(string clip, int frame)
    {
        if (!_frames.TryGetValue((clip, frame), out IImage? image))
        {
            Bitmap strip = StripOf(clip);
            int frameSize = strip.PixelSize.Height;
            image = new CroppedBitmap { Source = strip, SourceRect = new PixelRect(frame * frameSize, 0, frameSize, frameSize) };
            _frames[(clip, frame)] = image;
        }

        return image;
    }

    public BodyShape ShapeOf(string clip, int frame)
    {
        if (!_shapes.TryGetValue(clip, out BodyShape[]? shapes))
        {
            shapes = ReadShapes(StripOf(clip));
            _shapes[clip] = shapes;
        }

        return shapes[frame];
    }

    private Bitmap StripOf(string clip)
    {
        if (!_strips.TryGetValue(clip, out Bitmap? strip))
        {
            using Stream stream = AssetFiles.Open($"Sprites/strips/{clip}.png");
            strip = new Bitmap(stream);
            _strips[clip] = strip;
        }

        return strip;
    }

    private static BodyShape[] ReadShapes(Bitmap strip)
    {
        using WriteableBitmap copy = new(strip.PixelSize, strip.Dpi, PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using ILockedFramebuffer buffer = copy.Lock();
        strip.CopyPixels(buffer);

        byte[] pixels = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, pixels, 0, pixels.Length);

        int frameSize = strip.PixelSize.Height;
        BodyShape[] shapes = new BodyShape[strip.PixelSize.Width / frameSize];
        for (int frame = 0; frame < shapes.Length; frame++)
        {
            bool[] solid = new bool[frameSize * frameSize];
            for (int y = 0; y < frameSize; y++)
            {
                for (int x = 0; x < frameSize; x++)
                {
                    solid[(y * frameSize) + x] = pixels[(y * buffer.RowBytes) + (((frame * frameSize) + x) * BytesPerPixel) + AlphaByte] > 0;
                }
            }

            shapes[frame] = new BodyShape(frameSize, solid);
        }

        return shapes;
    }
}
