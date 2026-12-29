using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;

using Core.NoGravity;

namespace App.Controls;

public class FloatView : Control
{
    public static readonly StyledProperty<FloatLook?> LookProperty =
        AvaloniaProperty.Register<FloatView, FloatLook?>(nameof(Look));

    private const double PixelScale = 2;
    private static readonly RenderOptions PixelArt = new() { BitmapInterpolationMode = BitmapInterpolationMode.None, EdgeMode = EdgeMode.Aliased };
    private static readonly ImmutableSolidColorBrush DustColour = new(Color.FromRgb(0xFF, 0xF8, 0xE6));

    static FloatView()
    {
        AffectsRender<FloatView>(LookProperty);
    }

    public FloatLook? Look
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

        Point middle = new(Bounds.Width / 2, Bounds.Height / 2);
        using DrawingContext.PushedState pixelArt = context.PushRenderOptions(PixelArt);
        foreach (DustSpeck speck in Look.Dust)
        {
            double size = speck.Size * PixelScale;
            context.FillRectangle(DustColour, new Rect(middle.X + (speck.X * PixelScale), middle.Y + (speck.Y * PixelScale), size, size));
        }

        FloatPose pose = Look.Pose;
        FloatPicture picture = Look.Picture;
        Size sheetSize = new(picture.Width, picture.Height);
        Matrix turned = new(pose.Mirror * pose.Cosine, pose.Sine, -pose.Mirror * pose.Sine, pose.Cosine, middle.X, middle.Y);
        using DrawingContext.PushedState turn = context.PushTransform(turned);
        context.DrawImage(
            Look.Sheet,
            new Rect(new Point(picture.X, picture.Y), sheetSize),
            new Rect(new Point(picture.Edges.Left, picture.Edges.Top) * PixelScale, sheetSize * PixelScale));
    }
}
