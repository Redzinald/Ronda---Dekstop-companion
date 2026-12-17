using Avalonia.Controls;
using Avalonia.Platform;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.DragAndDrop;
using Core.Interfaces;
using Core.Pet;
using Core.Wander;

namespace App.Views;

public partial class PetWindow : Window
{
    private readonly GrabAndDrop _grabAndDrop;
    private readonly Wandering _wandering;
    private readonly Turning _turning;
    private readonly ClipPlayer _player;
    private readonly RefreshLoop _refreshLoop;
    private readonly SpriteLoader _sprites;
    private readonly IMouseCursor _cursor;

    public PetWindow(GrabAndDrop grabAndDrop, Wandering wandering, Turning turning, ClipPlayer player, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, SpriteLoader sprites, FrameTicker frameTicker, IMouseCursor cursor)
    {
        InitializeComponent();

        _grabAndDrop = grabAndDrop;
        _wandering = wandering;
        _turning = turning;
        _player = player;
        _refreshLoop = refreshLoop;
        _sprites = sprites;
        _cursor = cursor;
        ShowFrame();
        _player.ClipReplaced += ShowFrame;
        clickThroughWatcher.Watch(this, mouse =>
            _sprites.ShapeOf(_player.CurrentClip, _player.CurrentFrame).CatchesMouse(mouse, Position.ToCoordinates(), this.Dimensions(), _turning.Facing, _grabAndDrop.IsPressed));
        frameTicker.Start(NextFrame);
    }

    private void NextFrame()
    {
        Screen? screen = Screens.ScreenFromWindow(this);
        if (screen is not null)
        {
            Position = _wandering.Step(Position.ToCoordinates(), screen.ToSpaceWithoutTaskbar(), this.Dimensions()).ToPixelPoint();
        }

        ShowFrame();
    }

    private void StartMoving()
    {
        _refreshLoop.Run(MoveOneFrame);
    }

    private bool MoveOneFrame()
    {
        if (_grabAndDrop.IsPressed)
        {
            Coordinates? cursor = _cursor.GetPosition();
            Screen? screen = cursor is null ? null : Screens.ScreenFromPoint(cursor.ToPixelPoint()) ?? Screens.ScreenFromWindow(this);
            if (cursor is not null && screen is not null)
            {
                Position = _grabAndDrop.Hold(cursor, Position.ToCoordinates(), screen.ToSpaceWithoutTaskbar(), this.Dimensions()).ToPixelPoint();
                Dog.ShowFacing(_turning.Facing);
            }

            return true;
        }

        Screen? fallScreen = Screens.ScreenFromWindow(this);
        if (!_grabAndDrop.IsFalling || fallScreen is null)
        {
            return false;
        }

        Position = _grabAndDrop.FallStep(fallScreen.ToSpaceWithoutTaskbar(), this.Dimensions()).ToPixelPoint();
        return _grabAndDrop.IsFalling;
    }

    private void ShowFrame()
    {
        Dog.Source = _sprites.FrameOf(_player.CurrentClip, _player.CurrentFrame);
        Dog.ShowFacing(_turning.Facing);
    }
}
