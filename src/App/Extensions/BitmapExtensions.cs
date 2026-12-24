using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace App.Extensions;

public static class BitmapExtensions
{
    private const int BytesPerPixel = 4;
    private const int AlphaByte = 3;

    public static CroppedBitmap FrameInRows(this Bitmap picture, int frame, int columns, int width, int height)
    {
        return new CroppedBitmap { Source = picture, SourceRect = new PixelRect(frame % columns * width, frame / columns * height, width, height) };
    }

    public static WriteableBitmap ToGreyscale(this Bitmap picture)
    {
        return picture.WithEachPixel(pixel =>
        {
            byte light = (byte)Math.Round((0.114 * pixel[0]) + (0.587 * pixel[1]) + (0.299 * pixel[2]));
            pixel[0] = light;
            pixel[1] = light;
            pixel[2] = light;
        });
    }

    public static WriteableBitmap WithColours(this Bitmap picture, IReadOnlyDictionary<int, int> swap)
    {
        return picture.WithEachPixel(pixel =>
        {
            if (swap.TryGetValue((pixel[2] << 16) | (pixel[1] << 8) | pixel[0], out int colour))
            {
                pixel[0] = (byte)colour;
                pixel[1] = (byte)(colour >> 8);
                pixel[2] = (byte)(colour >> 16);
            }
        });
    }

    public static bool[] ToSolidPixels(this Bitmap picture)
    {
        bool[] solid = new bool[picture.PixelSize.Width * picture.PixelSize.Height];
        int at = 0;
        using WriteableBitmap copy = picture.WithEachPixel(pixel => solid[at++] = pixel[AlphaByte] > 0);
        return solid;
    }

    private static WriteableBitmap WithEachPixel(this Bitmap picture, PixelChange change)
    {
        WriteableBitmap changed = new(picture.PixelSize, picture.Dpi, PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using ILockedFramebuffer buffer = changed.Lock();
        picture.CopyPixels(buffer);

        byte[] pixels = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, pixels, 0, pixels.Length);
        for (int y = 0; y < buffer.Size.Height; y++)
        {
            for (int x = 0; x < buffer.Size.Width; x++)
            {
                change(pixels.AsSpan((y * buffer.RowBytes) + (x * BytesPerPixel), BytesPerPixel));
            }
        }

        Marshal.Copy(pixels, 0, buffer.Address, pixels.Length);
        return changed;
    }

    private delegate void PixelChange(Span<byte> pixel);
}
