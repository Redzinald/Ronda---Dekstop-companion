using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

using Core.Clothes;

namespace App.Controls;

public class DressedDogView : Control
{
    public static readonly StyledProperty<DogLook?> LookProperty =
        AvaloniaProperty.Register<DressedDogView, DogLook?>(nameof(Look));

    private const double PixelScale = 2;
    private static readonly RenderOptions PixelArt = new() { BitmapInterpolationMode = BitmapInterpolationMode.None, EdgeMode = EdgeMode.Aliased };

    static DressedDogView()
    {
        AffectsRender<DressedDogView>(LookProperty);
    }

    public DogLook? Look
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
        context.DrawImage(Look.Body, new Rect(Look.Body.Size), new Rect(Look.Body.Size * PixelScale));
        foreach (ClothesLayer layer in Look.Clothes)
        {
            ClothesOverlayPiece place = layer.Place;
            Size size = new(place.Width, place.Height);
            context.DrawImage(
                layer.Picture,
                new Rect(new Point(place.SourceX, place.SourceY), size),
                new Rect(new Point(place.X, place.Y) * PixelScale, size * PixelScale));
        }
    }
}
