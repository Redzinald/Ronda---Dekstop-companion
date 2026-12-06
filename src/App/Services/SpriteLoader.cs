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
    private readonly Dictionary<(string Clip, int Frame), BodyShape> _shapes = [];

    public static string ReadAnimationData()
    {
        using Stream stream = AssetLoader.Open(new Uri("avares://Ronda/Assets/Sprites/ronda_anim.json"));
        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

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
        if (!_shapes.TryGetValue((clip, frame), out BodyShape? shape))
        {
            shape = ReadShape(StripOf(clip), frame);
            _shapes[(clip, frame)] = shape;
        }

        return shape;
    }

    private Bitmap StripOf(string clip)
    {
        if (!_strips.TryGetValue(clip, out Bitmap? strip))
        {
            using Stream stream = AssetLoader.Open(new Uri($"avares://Ronda/Assets/Sprites/strips/{clip}.png"));
            strip = new Bitmap(stream);
            _strips[clip] = strip;
        }

        return strip;
    }

    private static BodyShape ReadShape(Bitmap strip, int frame)
    {
        using WriteableBitmap copy = new(strip.PixelSize, strip.Dpi, PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using ILockedFramebuffer buffer = copy.Lock();
        strip.CopyPixels(buffer);

        byte[] pixels = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, pixels, 0, pixels.Length);

        int frameSize = strip.PixelSize.Height;
        int frameLeft = frame * frameSize;
        bool[] solid = new bool[frameSize * frameSize];
        for (int y = 0; y < frameSize; y++)
        {
            for (int x = 0; x < frameSize; x++)
            {
                solid[(y * frameSize) + x] = pixels[(y * buffer.RowBytes) + ((frameLeft + x) * BytesPerPixel) + AlphaByte] > 0;
            }
        }

        return new BodyShape(frameSize, solid);
    }
}
