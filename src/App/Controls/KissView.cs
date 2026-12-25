using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

using Core.Tricks;

namespace App.Controls;

public class KissView : Control
{
    public static readonly StyledProperty<KissLook?> LookProperty =
        AvaloniaProperty.Register<KissView, KissLook?>(nameof(Look));

    private static readonly RenderOptions PixelArt = new() { BitmapInterpolationMode = BitmapInterpolationMode.None, EdgeMode = EdgeMode.Aliased };

    static KissView()
    {
        AffectsRender<KissView>(LookProperty);
    }

    public KissLook? Look
    {
        get => GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Look is null)
        {
            return;
        }

        using DrawingContext.PushedState pixelArt = context.PushRenderOptions(PixelArt);
        using DrawingContext.PushedState screenPixels = context.PushTransform(Matrix.CreateScale(1 / Look.Scaling, 1 / Look.Scaling));
        foreach (KissDraw draw in Look.Draws)
        {
            Rect area = new(draw.X, draw.Y, draw.Width, draw.Height);
            using DrawingContext.PushedState mirror = context.PushTransform(draw.IsMirrored ? new Matrix(-1, 0, 0, 1, 2 * area.Center.X, 0) : Matrix.Identity);
            context.DrawImage(Look.Pictures.Of(draw.Picture), new Rect(draw.SourceX, draw.SourceY, draw.SourceWidth, draw.SourceHeight), area);
        }
    }
}
