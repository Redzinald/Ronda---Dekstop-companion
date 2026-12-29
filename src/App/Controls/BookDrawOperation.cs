using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;

using App.Services;

using Core.Rulebook;

namespace App.Controls;

public sealed class BookDrawOperation(Rect bounds, BookPainter painter, BookPictures pictures, BookLook look) : ICustomDrawOperation
{
    public Rect Bounds => bounds;

    public bool HitTest(Point p)
    {
        return bounds.Contains(p);
    }

    public void Render(ImmediateDrawingContext context)
    {
        if (context.TryGetFeature<ISkiaSharpApiLeaseFeature>() is { } skia)
        {
            using ISkiaSharpApiLease lease = skia.Lease();
            pictures.DrawUnlessFreed(() => painter.Paint(lease.SkCanvas, pictures, look));
        }
    }

    public bool Equals(ICustomDrawOperation? other)
    {
        return ReferenceEquals(this, other);
    }

    public void Dispose()
    {
    }
}
