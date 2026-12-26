using Avalonia;
using Avalonia.Controls;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.Duck;
using Core.Hiding;
using Core.Interfaces;

namespace App.Views;

public partial class DuckWindow : Window
{
    public const string PictureFile = "duck.png";

    private const double PictureLeft = 27;

    private readonly SqueakyDuck _duck;
    private readonly FullscreenHiding _hiding;
    private readonly RefreshLoop _refreshLoop;
    private readonly IMouseCursor _cursor;
    private readonly SpriteLoader _sprites;

    public DuckWindow(SqueakyDuck duck, FullscreenHiding hiding, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher, IMouseCursor cursor, SpriteLoader sprites)
    {
        InitializeComponent();

        _duck = duck;
        _hiding = hiding;
        _refreshLoop = refreshLoop;
        _cursor = cursor;
        _sprites = sprites;
        _duck.Changed += Follow;
        _hiding.Changed += ShowWhileLoose;
        clickThroughWatcher.Watch(this, _duck.CatchesMouse);
        alwaysOnTopWatcher.Watch(this, WindowLayer.Duck);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => !_duck.IsShown);
    }

    private void Follow()
    {
        Draw();
        _refreshLoop.Run(FollowOneFrame);
    }

    private bool FollowOneFrame()
    {
        bool goesOn = _duck.Follow();
        Draw();
        return goesOn;
    }

    private void Draw()
    {
        if (_duck.IsShown)
        {
            DuckLook look = _duck.Look;
            int margin = (int)Math.Round(PictureLeft * RenderScaling);
            Duck.Source = _sprites.PropCellOf(PictureFile, (look.Row * SpriteFacts.DuckAngles) + look.Column, SpriteFacts.DuckAngles, SpriteFacts.DuckPictureSize);
            Duck.ShowFacing(look.Facing);
            Position = new PixelPoint(look.TopLeft.X - margin, look.TopLeft.Y - margin);
        }

        ShowWhileLoose();
    }

    private void ShowWhileLoose()
    {
        this.ShowWhen(_duck.IsShown && !_hiding.Covers(_duck.Center));
    }
}
