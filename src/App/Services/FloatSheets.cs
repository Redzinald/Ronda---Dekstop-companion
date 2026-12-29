using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Media.Imaging;

using Core.NoGravity;

namespace App.Services;

public class FloatSheets(FloatClipCatalog clips)
{
    private const int BytesPerPixel = 4;
    private const int AlphaByte = 3;

    private IReadOnlyDictionary<string, Bitmap>? _sheets;

    public bool AreOpen => _sheets is not null;

    public async Task Open()
    {
        _sheets = await Task.Run(() => clips.Clips.ToDictionary(clip => clip.Key, clip => AssetFiles.OpenBitmap($"Sprites/{clip.Value.File}")));
    }

    public void Close()
    {
        foreach (Bitmap sheet in _sheets?.Values ?? [])
        {
            sheet.Dispose();
        }

        _sheets = null;
    }

    public Bitmap Of(string clip)
    {
        return _sheets![clip];
    }

    public bool IsSolid(SheetPixel at)
    {
        if (_sheets is null)
        {
            return false;
        }

        byte[] pixel = new byte[BytesPerPixel];
        GCHandle pinned = GCHandle.Alloc(pixel, GCHandleType.Pinned);
        try
        {
            _sheets[at.Clip].CopyPixels(new PixelRect(at.X, at.Y, 1, 1), pinned.AddrOfPinnedObject(), BytesPerPixel, BytesPerPixel);
        }
        finally
        {
            pinned.Free();
        }

        return pixel[AlphaByte] > 0;
    }
}
