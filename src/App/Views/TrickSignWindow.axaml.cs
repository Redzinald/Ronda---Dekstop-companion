using Avalonia.Controls;
using Avalonia.Media.Imaging;

using App.Controls;
using App.Extensions;
using App.Services;

using Core.Tricks;

namespace App.Views;

public partial class TrickSignWindow : Window
{
    private readonly TrickSign _sign;
    private Bitmap? _pictures;

    public TrickSignWindow(TrickSign sign, Performing performing, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher)
    {
        InitializeComponent();

        _sign = sign;
        performing.Changed += () =>
        {
            if (performing.Lesson is not null)
            {
                _ = Pictures();
            }
        };
        sign.Changed += ShowSign;
        ScalingChanged += (_, _) => Cover();
        clickThroughWatcher.Watch(this, _ => false);
        alwaysOnTopWatcher.Watch(this, WindowLayer.TrickSign);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => _sign.Strip is null);
    }

    private Bitmap Pictures()
    {
        return _pictures ??= AssetFiles.OpenBitmap("Sprites/trick_sign.png");
    }

    private void Cover()
    {
        if (_sign.Strip is { } strip)
        {
            this.Cover(strip);
        }
    }

    private void ShowSign()
    {
        if (_sign.Look is not { } look)
        {
            Sign.Look = null;
            this.HideOnceRendered(() => _sign.Strip is null);
            return;
        }

        Sign.Look = new TrickSignLook(look, Pictures());
        if (!IsVisible)
        {
            Cover();
            Show();
            Cover();
        }
    }
}
