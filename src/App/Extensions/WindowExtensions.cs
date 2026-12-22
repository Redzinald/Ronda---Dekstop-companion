using Avalonia;
using Avalonia.Controls;

namespace App.Extensions;

public static class WindowExtensions
{
    private const int OffScreen = -32000;

    public static void RenderOffScreenThenHide(this Window window, Func<bool> stillHidden)
    {
        window.Position = new PixelPoint(OffScreen, OffScreen);
        window.Show();
        window.RequestAnimationFrame(_ => window.RequestAnimationFrame(_ =>
        {
            if (stillHidden())
            {
                window.Hide();
            }
        }));
    }

    public static void BringToFrontWithoutFocus(this Window window)
    {
        window.Topmost = false;
        window.Topmost = true;
    }
}
