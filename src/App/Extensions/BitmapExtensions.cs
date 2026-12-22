using System.Runtime.InteropServices;

using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace App.Extensions;

public static class BitmapExtensions
{
    private const int BytesPerPixel = 4;

    public static WriteableBitmap ToGreyscale(this Bitmap picture)
    {
        WriteableBitmap grey = new(picture.PixelSize, picture.Dpi, PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using ILockedFramebuffer buffer = grey.Lock();
        picture.CopyPixels(buffer);

        byte[] pixels = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, pixels, 0, pixels.Length);
        for (int y = 0; y < buffer.Size.Height; y++)
        {
            for (int x = 0; x < buffer.Size.Width; x++)
            {
                int blue = (y * buffer.RowBytes) + (x * BytesPerPixel);
                byte light = (byte)Math.Round((0.114 * pixels[blue]) + (0.587 * pixels[blue + 1]) + (0.299 * pixels[blue + 2]));
                pixels[blue] = light;
                pixels[blue + 1] = light;
                pixels[blue + 2] = light;
            }
        }

        Marshal.Copy(pixels, 0, buffer.Address, pixels.Length);
        return grey;
    }
}
