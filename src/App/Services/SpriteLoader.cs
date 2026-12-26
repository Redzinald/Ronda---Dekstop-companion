using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

using App.Extensions;

using Core.Clothes;
using Core.Pet;

namespace App.Services;

public class SpriteLoader(CoatChoice coat)
{
    private readonly Dictionary<string, Bitmap> _bitmaps = [];
    private readonly Dictionary<(Coat Coat, string Clip, int Frame), IImage> _frames = [];
    private readonly Dictionary<string, BodyShape[]> _shapes = [];
    private readonly Dictionary<(string File, int Frame), IImage> _propFrames = [];

    public IImage FrameOf(string clip, int frame)
    {
        if (!_frames.TryGetValue((coat.Coat, clip, frame), out IImage? image))
        {
            Bitmap strip = StripOf(clip);
            int frameSize = strip.PixelSize.Height;
            image = new CroppedBitmap { Source = strip, SourceRect = new PixelRect(frame * frameSize, 0, frameSize, frameSize) };
            _frames[(coat.Coat, clip, frame)] = image;
        }

        return image;
    }

    public IImage PropFrameOf(string file, int frame, int frameWidth)
    {
        if (!_propFrames.TryGetValue((file, frame), out IImage? image))
        {
            Bitmap strip = BitmapAt($"Sprites/props/{file}");
            image = new CroppedBitmap { Source = strip, SourceRect = new PixelRect(frame * frameWidth, 0, frameWidth, strip.PixelSize.Height) };
            _propFrames[(file, frame)] = image;
        }

        return image;
    }

    public IImage PropCellOf(string file, int cell, int columns, int size)
    {
        if (!_propFrames.TryGetValue((file, cell), out IImage? image))
        {
            image = BitmapAt($"Sprites/props/{file}").FrameInRows(cell, columns, size, size);
            _propFrames[(file, cell)] = image;
        }

        return image;
    }

    public bool[] SolidPixelsOf(string file)
    {
        return BitmapAt($"Sprites/props/{file}").ToSolidPixels();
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
        string silver = $"Sprites/strips_silver/{clip}.png";
        return BitmapAt(coat.Coat == Coat.Silver && AssetFiles.Exists(silver) ? silver : $"Sprites/strips/{clip}.png");
    }

    private Bitmap BitmapAt(string path)
    {
        if (!_bitmaps.TryGetValue(path, out Bitmap? bitmap))
        {
            bitmap = AssetFiles.OpenBitmap(path);
            _bitmaps[path] = bitmap;
        }

        return bitmap;
    }

    private static BodyShape[] ReadShapes(Bitmap strip)
    {
        bool[] stripPixels = strip.ToSolidPixels();
        int stripWidth = strip.PixelSize.Width;
        int frameSize = strip.PixelSize.Height;
        BodyShape[] shapes = new BodyShape[stripWidth / frameSize];
        for (int frame = 0; frame < shapes.Length; frame++)
        {
            bool[] solid = new bool[frameSize * frameSize];
            for (int y = 0; y < frameSize; y++)
            {
                Array.Copy(stripPixels, (y * stripWidth) + (frame * frameSize), solid, y * frameSize, frameSize);
            }

            shapes[frame] = new BodyShape(frameSize, solid);
        }

        return shapes;
    }
}
