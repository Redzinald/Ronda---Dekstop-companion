using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;

using Core.Menu;
using Core.Tricks;

namespace App.Controls;

public class TrickSignView : Control
{
    public static readonly StyledProperty<TrickSignLook?> LookProperty =
        AvaloniaProperty.Register<TrickSignView, TrickSignLook?>(nameof(Look));

    private static readonly RenderOptions PixelArt = new() { BitmapInterpolationMode = BitmapInterpolationMode.None, EdgeMode = EdgeMode.Aliased };
    private static readonly IImmutableBrush[] EarthByDay = [Brush(0xFF5F3D25), Brush(0xFF462B17), Brush(0xFF6D4A2E)];
    private static readonly IImmutableBrush[] EarthByNight = [Brush(0xFF33263A), Brush(0xFF231929), Brush(0xFF3E2F45)];

    static TrickSignView()
    {
        AffectsRender<TrickSignView>(LookProperty);
    }

    public TrickSignLook? Look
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
        foreach (SignDraw draw in Look.Sign.Draws)
        {
            context.DrawImage(Look.Pictures, new Rect(draw.SourceX, draw.SourceY, draw.Width, draw.Height), new Rect(draw.X, draw.Y, draw.Width, draw.Height));
        }

        IImmutableBrush[] earth = Look.Sign.Time == DayOrNight.Night ? EarthByNight : EarthByDay;
        foreach (SignClod clod in Look.Sign.Clods)
        {
            context.FillRectangle(earth[clod.Shade], new Rect(clod.X, clod.Y, clod.Width, clod.Height));
        }
    }

    private static ImmutableSolidColorBrush Brush(uint colour)
    {
        return new ImmutableSolidColorBrush(colour);
    }
}
