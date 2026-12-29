using SkiaSharp;

using Core.Rulebook;

namespace App.Services;

public sealed class BookPictures : IDisposable
{
    private const int DustFrames = 20;
    private const int DustColumns = 5;
    private const int DustWidth = 720;
    private const int DustHeight = 550;

    private static readonly string[] Names = ["cover", "front", "strap", "tag", "mask", "eaten", "p0n", .. Enumerable.Range(0, BookLayout.LastPage + 1).Select(page => $"p{page}")];

    private readonly Lock _lock = new();
    private bool _isFreed;

    private BookPictures(Dictionary<string, SKImage> pictures, IReadOnlyList<SKImage> sheets, IReadOnlyList<SKImage> dust)
    {
        Cover = pictures["cover"];
        Lid = pictures["front"];
        Strap = pictures["strap"];
        Tag = pictures["tag"];
        Eaten = pictures["eaten"];
        ContentsWithoutTabs = pictures["p0n"];
        Pages = [.. Enumerable.Range(0, BookLayout.LastPage + 1).Select(page => pictures[$"p{page}"])];
        Sheets = sheets;
        Dust = dust;
    }

    public SKImage Cover { get; }

    public SKImage Lid { get; }

    public SKImage Strap { get; }

    public SKImage Tag { get; }

    public SKImage Eaten { get; }

    public SKImage ContentsWithoutTabs { get; }

    public IReadOnlyList<SKImage> Pages { get; }

    public IReadOnlyList<SKImage> Sheets { get; }

    public IReadOnlyList<SKImage> Dust { get; }

    public static async Task<BookPictures> LoadAsync()
    {
        Dictionary<string, byte[]> files = Names.ToDictionary(name => name, name => AssetFiles.ReadBytes($"Book/{name}.png"));
        byte[] dust = AssetFiles.ReadBytes("Book/dust.webp");
        return await Task.Run(() => Decode(files, dust));
    }

    public static BookPictures Decode(IReadOnlyDictionary<string, byte[]> files, byte[] dust)
    {
        Dictionary<string, SKImage> pictures = files.ToDictionary(file => file.Key, file => Decode(file.Value));
        using SKImage mask = pictures["mask"];
        List<SKImage> sheets = [.. Enumerable.Range(0, BookLayout.LastPage + 1).Select(page => PaperOf(pictures[$"p{page}"], mask))];
        return new BookPictures(pictures, sheets, CutDust(dust));
    }

    public void DrawUnlessFreed(Action draw)
    {
        lock (_lock)
        {
            if (!_isFreed)
            {
                draw();
            }
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _isFreed = true;
            foreach (SKImage picture in (IEnumerable<SKImage>)[Cover, Lid, Strap, Tag, Eaten, ContentsWithoutTabs, .. Pages, .. Sheets, .. Dust])
            {
                picture.Dispose();
            }
        }
    }

    private static SKImage Decode(byte[] file)
    {
        using SKBitmap bitmap = SKBitmap.Decode(file);
        bitmap.SetImmutable();
        return SKImage.FromBitmap(bitmap);
    }

    private static SKImage PaperOf(SKImage page, SKImage mask)
    {
        using SKSurface surface = SKSurface.Create(new SKImageInfo(page.Width, page.Height, SKImageInfo.PlatformColorType, SKAlphaType.Premul));
        using SKPaint cut = new() { BlendMode = SKBlendMode.DstIn };
        surface.Canvas.Clear();
        surface.Canvas.DrawImage(page, 0, 0);
        surface.Canvas.DrawImage(mask, 0, 0, cut);
        return surface.Snapshot();
    }

    private static List<SKImage> CutDust(byte[] file)
    {
        using SKBitmap all = SKBitmap.Decode(file);
        List<SKImage> frames = [];
        for (int i = 0; i < DustFrames; i++)
        {
            using SKBitmap frame = new(new SKImageInfo(DustWidth, DustHeight, all.ColorType, all.AlphaType));
            using SKCanvas canvas = new(frame);
            canvas.Clear();
            canvas.DrawBitmap(all, -DustWidth * (i % DustColumns), -DustHeight * (i / DustColumns));
            canvas.Flush();
            frame.SetImmutable();
            frames.Add(SKImage.FromBitmap(frame));
        }

        return frames;
    }
}
