using Avalonia;
using Avalonia.Controls;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.Duck;
using Core.Hiding;

namespace App.Views;

public partial class SqueakLinesWindow : Window
{
    private const string PictureFile = "squeak_lines.png";

    private readonly SqueakLines _lines;
    private readonly FullscreenHiding _hiding;
    private readonly SpriteLoader _sprites;

    public SqueakLinesWindow(SqueakLines lines, FullscreenHiding hiding, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher, SpriteLoader sprites)
    {
        InitializeComponent();

        _lines = lines;
        _hiding = hiding;
        _sprites = sprites;
        _lines.Started += () => refreshLoop.Run(ShowOneFrame);
        clickThroughWatcher.Watch(this, _ => false);
        alwaysOnTopWatcher.Watch(this, WindowLayer.SqueakLines);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => _lines.Look is null);
    }

    private bool ShowOneFrame()
    {
        SqueakLook? look = _lines.Look;
        if (look is not null)
        {
            int middle = (int)Math.Round(Width / 2 * RenderScaling);
            Lines.Source = _sprites.PropCellOf(PictureFile, (look.Row * SpriteFacts.SqueakLinesFrames) + look.Column, SpriteFacts.SqueakLinesFrames, SpriteFacts.SqueakLinesSize);
            Lines.ShowFacing(look.Facing);
            Position = new PixelPoint(look.Center.X - middle, look.Center.Y - middle);
        }

        this.ShowWhen(look is not null && !_hiding.Covers(look.Center));
        return look is not null;
    }
}
