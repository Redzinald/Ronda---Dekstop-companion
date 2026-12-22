using Avalonia.Controls;
using Avalonia.Platform;

using App.Extensions;
using App.Services;

using Core.Ground;
using Core.Hiding;
using Core.Interfaces;
using Core.Pet;
using Core.Play;

namespace App.Views;

public partial class BallWindow : Window
{
    private readonly Ball _ball;
    private readonly FullscreenHiding _hiding;
    private readonly RefreshLoop _refreshLoop;
    private readonly IMouseCursor _cursor;
    private bool _inHisMouth;

    public BallWindow(Ball ball, FullscreenHiding hiding, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher, IMouseCursor cursor)
    {
        InitializeComponent();

        _ball = ball;
        _hiding = hiding;
        _refreshLoop = refreshLoop;
        _cursor = cursor;
        _ball.Launched += Fly;
        _ball.Carried += ShowInHisMouth;
        _hiding.Changed += ShowWhileOut;
        clickThroughWatcher.Watch(this, _ball.CatchesMouse);
        alwaysOnTopWatcher.Watch(this);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => !_ball.IsOut);
    }

    private void Fly()
    {
        _inHisMouth = false;
        Position = _ball.Position.ToPixelPoint();
        ShowWhileOut();
        StartMoving();
    }

    private void ShowInHisMouth()
    {
        Position = _ball.Position.ToPixelPoint();
        ShowWhileOut();
        if (!_inHisMouth && IsVisible)
        {
            _inHisMouth = true;
            this.BringToFrontWithoutFocus();
        }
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

    private void ShowWhileOut()
    {
        bool shown = _ball.IsOut && !_hiding.Covers(_ball.Center);
        if (shown && !IsVisible)
        {
            Show();
        }
        else if (!shown && IsVisible)
        {
            Hide();
        }
    }
}
