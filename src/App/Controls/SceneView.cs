using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;

using App.Services;

using Core.Menu.Scene;

namespace App.Controls;

public class SceneView : Control
{
    public static readonly StyledProperty<IReadOnlyList<SceneDraw>?> DrawsProperty =
        AvaloniaProperty.Register<SceneView, IReadOnlyList<SceneDraw>?>(nameof(Draws));

    public static readonly StyledProperty<ScenePictures?> PicturesProperty =
        AvaloniaProperty.Register<SceneView, ScenePictures?>(nameof(Pictures));

    private const double PixelScale = 2;
    private static readonly RenderOptions PixelArt = new() { BitmapInterpolationMode = BitmapInterpolationMode.None };

    private readonly Dictionary<uint, IBrush> _brushes = [];

    static SceneView()
    {
        AffectsRender<SceneView>(DrawsProperty, PicturesProperty);
    }

    public IReadOnlyList<SceneDraw>? Draws
    {
        get => GetValue(DrawsProperty);
        set => SetValue(DrawsProperty, value);
    }

    public ScenePictures? Pictures
    {
        get => GetValue(PicturesProperty);
        set => SetValue(PicturesProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Draws is null || Pictures is null)
        {
            return;
        }

        using DrawingContext.PushedState pixelArt = context.PushRenderOptions(PixelArt);
        foreach (SceneDraw draw in Draws)
        {
            Rect area = new(draw.X, draw.Y, draw.Width, draw.Height);
            if (draw is SceneSprite sprite)
            {
                Rect frame = new(0, sprite.Frame * sprite.Height / PixelScale, sprite.Width / PixelScale, sprite.Height / PixelScale);
                using DrawingContext.PushedState opacity = context.PushOpacity(sprite.Opacity);
                context.DrawImage(Pictures.Of(sprite.Picture), frame, area);
            }
            else if (draw is SceneBlock block)
            {
                context.FillRectangle(BrushOf(block.Color), area);
            }
        }
    }

    private IBrush BrushOf(uint color)
    {
        if (!_brushes.TryGetValue(color, out IBrush? brush))
        {
            brush = new ImmutableSolidColorBrush(color);
            _brushes[color] = brush;
        }

        return brush;
    }
}
