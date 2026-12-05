using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.Ground;
using Core.Pet;

namespace App.Views;

public partial class PetWindow : Window
{
    private readonly Drag _drag;
    private readonly Turning _turning;
    private readonly Fall _fall;
    private readonly RefreshLoop _refreshLoop;
    private readonly SpriteLoader _sprites;

    public PetWindow(Drag drag, Turning turning, Fall fall, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, SpriteLoader sprites)
    {
        InitializeComponent();

        _drag = drag;
        _turning = turning;
        _fall = fall;
        _refreshLoop = refreshLoop;
        _sprites = sprites;
        ShowPose();
        clickThroughWatcher.Start(this);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        StartFalling();
    }

    private void OnDogPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            PixelPoint cursor = this.PointToScreen(e.GetPosition(this));
            _fall.Stop();
            _drag.Grab(cursor.ToCoordinates());
            e.Pointer.Capture(Dog);
            ShowPose();
            FollowCursor(cursor);
        }
    }

    private void OnDogMoved(object? sender, PointerEventArgs e)
    {
        if (_drag.IsActive)
        {
            FollowCursor(this.PointToScreen(e.GetPosition(this)));
        }
    }

    private void OnDogReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
    }

    private void OnDogCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_drag.IsActive)
        {
            _drag.Release();
            StartFalling();
        }
    }

    private void StartFalling()
    {
        _fall.Start(Position.ToCoordinates());
        ShowPose();
        _refreshLoop.Run(FallOneFrame);
    }

    private void FollowCursor(PixelPoint cursor)
    {
        Screen? screen = Screens.ScreenFromPoint(cursor) ?? Screens.ScreenFromWindow(this);
        if (screen is not null)
        {
            Position = _drag.Follow(cursor.ToCoordinates(), screen.ToSpaceWithoutTaskbar(), this.DimensionsAt(RenderScaling)).ToPixelPoint();
            Dog.ShowFacing(_turning.Facing);
        }
    }

    private bool FallOneFrame()
    {
        Screen? screen = Screens.ScreenFromWindow(this);
        if (!_fall.IsFalling || screen is null)
        {
            return false;
        }

        Position = _fall.Update(screen.ToSpaceWithoutTaskbar(), this.DimensionsAt(RenderScaling)).ToPixelPoint();
        if (!_fall.IsFalling)
        {
            ShowPose();
        }

        return _fall.IsFalling;
    }

    private void ShowPose()
    {
        Dog.Source = _sprites.ImageOf(ClipChooser.For(_drag.IsActive, _fall.IsFalling));
    }
}
