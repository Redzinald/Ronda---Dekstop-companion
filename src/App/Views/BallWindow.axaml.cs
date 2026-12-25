using Avalonia.Controls;
using Avalonia.Platform;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.Ground;
using Core.Hiding;
using Core.Interfaces;
using Core.Pet;
using Core.Play;

namespace App.Views;

public partial class BallWindow : Window
{
    private readonly Ball _ball;
    private readonly ToyInPlay _toy;
    private readonly FullscreenHiding _hiding;
    private readonly RefreshLoop _refreshLoop;
    private readonly IMouseCursor _cursor;
    private readonly SpriteLoader _sprites;

    public BallWindow(Ball ball, ToyInPlay toy, FullscreenHiding hiding, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher, IMouseCursor cursor, SpriteLoader sprites)
    {
        InitializeComponent();

        _ball = ball;
        _toy = toy;
        _hiding = hiding;
        _refreshLoop = refreshLoop;
        _cursor = cursor;
        _sprites = sprites;
        ShowPicture();
        _ball.Launched += Fly;
        _ball.Carried += ShowInHisMouth;
        _ball.Gone += ShowWhileOut;
        _hiding.Changed += ShowWhileOut;
        clickThroughWatcher.Watch(this, _ball.CatchesMouse);
        alwaysOnTopWatcher.Watch(this, WindowLayer.Ball);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => !_ball.IsOut);
    }

    private void Fly()
    {
        ShowPicture();
        Position = _ball.Position.ToPixelPoint();
        ShowWhileOut();
        StartMoving();
    }

    private void ShowInHisMouth()
    {
        Position = _ball.Position.ToPixelPoint();
        ShowWhileOut();
    }

    private void StartMoving()
    {
        _refreshLoop.Run(MoveOneFrame);
    }

    private bool MoveOneFrame()
    {
        if (!_ball.IsHeld)
        {
            List<SpaceWithoutTaskbar> workAreas = _hiding.WithoutFullscreen(Screens.All.Select(each => each.ToSpaceWithoutTaskbar()));
            Position = _ball.Step(workAreas).ToPixelPoint();
            ShowPicture();
            ShowWhileOut();
            return _ball.IsMoving;
        }

        Coordinates? cursor = _cursor.GetPosition();
        Screen? screen = cursor is null ? null : Screens.ScreenFromPoint(cursor.ToPixelPoint()) ?? Screens.ScreenFromWindow(this);
        if (cursor is not null && screen is not null)
        {
            Position = _ball.Hold(cursor, screen.ToSpaceWithoutTaskbar()).ToPixelPoint();
            ShowWhileOut();
        }

        return true;
    }

    private void ShowPicture()
    {
        BallImage.Source = _sprites.PropFrameOf(_toy.Toy.ToPictureFile(), _toy.Picture, SpriteFacts.BallSize);
    }

    private void ShowWhileOut()
    {
        this.ShowWhen(_ball.IsOut && !_hiding.Covers(_ball.Center));
    }
}
