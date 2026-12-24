using Avalonia.Controls;
using Avalonia.Media;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.BoneCollect;
using Core.Hiding;

namespace App.Views;

public partial class BoneWindow : Window
{
    private readonly BoneShow _show;
    private readonly FullscreenHiding _hiding;
    private readonly RefreshLoop _refreshLoop;
    private readonly SpriteLoader _sprites;

    public BoneWindow(BoneShow show, FullscreenHiding hiding, RefreshLoop refreshLoop, SpriteLoader sprites, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher)
    {
        InitializeComponent();

        _show = show;
        _hiding = hiding;
        _refreshLoop = refreshLoop;
        _sprites = sprites;
        BoneImage.Source = PictureOf(SpriteFacts.BoneShineStrip, 0);
        BoneImage.Source = PictureOf(SpriteFacts.BoneFlyStrip, 0);
        _show.Started += Play;
        clickThroughWatcher.Watch(this, _ => false);
        alwaysOnTopWatcher.Watch(this, WindowLayer.Bone);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => _show.Now is null);
    }

    private void Play()
    {
        ShowFrame();
        _refreshLoop.Run(ShowFrame);
    }

    private bool ShowFrame()
    {
        BoneShowLook? look = _show.Now;
        if (look is not null)
        {
            BoneImage.Source = PictureOf(look.Strip, look.Frame);
            Position = look.Position.ToPixelPoint();
        }

        bool shown = look is not null && !_hiding.Covers(look.BoneCenter);
        if (shown && !IsVisible)
        {
            Show();
        }
        else if (!shown && IsVisible)
        {
            Hide();
        }

        return look is not null;
    }

    private IImage PictureOf(string strip, int frame)
    {
        return _sprites.PropFrameOf($"{strip}.png", frame, SpriteFacts.BoneShowWidth);
    }
}
