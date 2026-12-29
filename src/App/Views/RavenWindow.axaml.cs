using Avalonia.Controls;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.Tricks;

namespace App.Views;

public partial class RavenWindow : Window
{
    private const double SpriteScale = 2;
    private const string PictureFile = "raven.png";

    private readonly Raven _raven;
    private readonly SpriteLoader _sprites;

    public RavenWindow(Raven raven, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher, SpriteLoader sprites)
    {
        InitializeComponent();

        _raven = raven;
        _sprites = sprites;
        raven.Changed += ShowRaven;
        ScalingChanged += (_, _) => Cover();
        clickThroughWatcher.Watch(this, _ => false);
        alwaysOnTopWatcher.Watch(this, WindowLayer.Raven);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => _raven.Strip is null);
    }

    private void Cover()
    {
        if (_raven.Strip is { } strip)
        {
            this.Cover(strip);
        }
    }

    private void ShowRaven()
    {
        Bird.IsVisible = _raven.Look is not null;
        if (_raven.Look is not { } look)
        {
            this.HideOnceRendered(() => _raven.Strip is null);
            return;
        }

        Bird.Source = _sprites.PropFrameOf(PictureFile, look.Picture, SpriteFacts.RavenWidth);
        Bird.ShowFacing(look.Facing);
        Canvas.SetLeft(Bird, SpriteScale * look.Left);
        Canvas.SetTop(Bird, SpriteScale * look.Top);
        if (!IsVisible)
        {
            Cover();
            Show();
            Cover();
        }
    }
}
