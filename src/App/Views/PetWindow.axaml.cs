using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform;

using App.Extensions;
using App.Services;

using Core.Abstractions;
using Core.Animation;
using Core.Pet;

namespace App.Views;

public partial class PetWindow : Window
{
    private readonly GrabAndDrop _grabAndDrop;
    private readonly Turning _turning;
    private readonly ClipPlayer _player;
    private readonly RefreshLoop _refreshLoop;
    private readonly SpriteLoader _sprites;
    private readonly IMouseCursor _cursor;

    public PetWindow(GrabAndDrop grabAndDrop, Turning turning, ClipPlayer player, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, SpriteLoader sprites, FrameTicker frameTicker, IMouseCursor cursor)
    {
        InitializeComponent();

        _grabAndDrop = grabAndDrop;
        _turning = turning;
        _player = player;
        _refreshLoop = refreshLoop;
        _sprites = sprites;
        _cursor = cursor;
        ShowFrame();
        clickThroughWatcher.Start(this);
        frameTicker.Start(ShowFrame);
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        _grabAndDrop.Drop(Position.ToCoordinates());
        StartMoving();
    }

    private void OnDogPressed(object? sender, PointerPressedEventArgs e)
    {
        Coordinates? cursor = _cursor.GetPosition();
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && cursor is not null)
        {
            _grabAndDrop.Press(cursor, Position.ToCoordinates(), this.DimensionsAt(RenderScaling));
            e.Pointer.Capture(Dog);
            StartMoving();
        }
    }

    private void OnDogReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
    }

    private void OnDogCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_grabAndDrop.IsHeld)
        {
            _grabAndDrop.Release(Position.ToCoordinates());
            StartMoving();
        }
    }

    private void StartMoving()
    {
        ShowFrame();
        _refreshLoop.Run(MoveOneFrame);
    }

    private bool MoveOneFrame()
    {
        if (_grabAndDrop.IsHeld)
        {
            Coordinates? cursor = _cursor.GetPosition();
            Screen? screen = cursor is null ? null : Screens.ScreenFromPoint(cursor.ToPixelPoint()) ?? Screens.ScreenFromWindow(this);
            if (cursor is not null && screen is not null)
            {
                Position = _grabAndDrop.Hold(cursor, screen.ToSpaceWithoutTaskbar(), this.DimensionsAt(RenderScaling)).ToPixelPoint();
                Dog.ShowFacing(_turning.Facing);
            }

            return true;
        }

        Screen? fallScreen = Screens.ScreenFromWindow(this);
        if (!_grabAndDrop.IsFalling || fallScreen is null)
        {
            return false;
        }

        Position = _grabAndDrop.FallStep(fallScreen.ToSpaceWithoutTaskbar(), this.DimensionsAt(RenderScaling)).ToPixelPoint();
        if (!_grabAndDrop.IsFalling)
        {
            ShowFrame();
        }

        return _grabAndDrop.IsFalling;
    }

    private void ShowFrame()
    {
        Dog.Source = _sprites.FrameOf(_player.CurrentClip, _player.CurrentFrame);
    }
}
