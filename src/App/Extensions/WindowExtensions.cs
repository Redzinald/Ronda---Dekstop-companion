using Avalonia;
using Avalonia.Controls;

using Core.Tricks;

namespace App.Extensions;

public static class WindowExtensions
{
    private const int OffScreen = -32000;

    public static void ShowWhen(this Window window, bool shown)
    {
        if (shown && !window.IsVisible)
        {
            window.Show();
        }
        else if (!shown && window.IsVisible)
        {
            window.Hide();
        }
    }

    public static void Cover(this Window window, ScreenStrip strip)
    {
        double scaling = strip.SpriteScale / SignShow.PixelsPerSpritePixel;
        window.Position = new PixelPoint(strip.X, strip.Y);
        window.Width = strip.Width / scaling;
        window.Height = strip.Height / scaling;
    }

    public static void RenderOffScreenThenHide(this Window window, Func<bool> stillHidden)
    {
        window.Position = new PixelPoint(OffScreen, OffScreen);
        window.Show();
        window.HideOnceRendered(stillHidden);
    }

    public static void HideOnceRendered(this Window window, Func<bool> stillHidden)
    {
        window.RequestAnimationFrame(_ => window.RequestAnimationFrame(_ =>
        {
            if (stillHidden())
            {
                window.Hide();
            }
        }));
    }
}
