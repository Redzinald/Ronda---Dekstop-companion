using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Threading;

using App.Controls;
using App.Extensions;
using App.Services;

using Core.Hiding;
using Core.Interfaces;
using Core.NoGravity;
using Core.Pet;

namespace App.Views;

public partial class NoGravityWindow : Window
{
    private const double DogSize = 192;

    private readonly NoGravityTrip _trip;
    private readonly FloatClipCatalog _clips;
    private readonly FloatSheets _sheets;
    private readonly PetWindow _pet;
    private readonly FullscreenHiding _hiding;
    private readonly RefreshLoop _refreshLoop;
    private readonly IMouseCursor _cursor;
    private bool _isOpening;

    public NoGravityWindow(NoGravityTrip trip, FloatClipCatalog clips, FloatSheets sheets, PetWindow pet, FullscreenHiding hiding, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher, IMouseCursor cursor)
    {
        InitializeComponent();

        _trip = trip;
        _clips = clips;
        _sheets = sheets;
        _pet = pet;
        _hiding = hiding;
        _refreshLoop = refreshLoop;
        _cursor = cursor;
        _trip.Changed += OpenOrCloseSheets;
        _trip.Started += TakeTheDog;
        _hiding.Changed += ShowWhileFloating;
        clickThroughWatcher.Watch(this, CatchesMouse);
        alwaysOnTopWatcher.Watch(this, WindowLayer.NoGravity);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => !_trip.IsOn);
        Dispatcher.UIThread.Post(OpenOrCloseSheets);
    }

    private bool CatchesMouse(Coordinates mouse)
    {
        return _trip.IsPressed || (_trip.PixelUnder(mouse) is { } pixel && _sheets.IsSolid(pixel));
    }

    private async void OpenOrCloseSheets()
    {
        if (_isOpening)
        {
            return;
        }

        if (_trip.WearsTheCostume && !_sheets.AreOpen)
        {
            _isOpening = true;
            await _sheets.Open();
            _isOpening = false;
        }

        if (!_trip.WearsTheCostume && !_trip.IsOn)
        {
            _sheets.Close();
        }

        _trip.ArePicturesReady = _sheets.AreOpen;
    }

    private void TakeTheDog()
    {
        Draw();
        ShowWhileFloating();
        Draw();
        RequestAnimationFrame(_ => RequestAnimationFrame(_ =>
        {
            if (_trip.IsOn)
            {
                _pet.HideTheDog();
            }
        }));
        _refreshLoop.Run(FollowOneFrame);
    }

    private bool FollowOneFrame()
    {
        Coordinates? cursor = _cursor.GetPosition();
        PixelPoint at = (_trip.Stage == NoGravityStage.Held && cursor is not null ? cursor : _trip.Middle).ToPixelPoint();
        if ((Screens.ScreenFromPoint(at) ?? _pet.DogScreen) is not { } screen)
        {
            return _trip.IsOn;
        }

        _trip.Step(cursor, screen.ToSpaceWithoutTaskbar(), DogSizeOn(screen));
        _pet.MoveDogTo(_trip.DogPosition);
        if (_trip.IsOn)
        {
            Draw();
            return true;
        }

        _pet.ShowTheDogFalling();
        Dog.Look = null;
        this.HideOnceRendered(() => !_trip.IsOn);
        return false;
    }

    private void Draw()
    {
        FloatPose pose = _trip.Pose;
        Dog.Look = new FloatLook(_sheets.Of(pose.Clip), _clips.PictureOf(pose), pose, _trip.DustAroundHim);
        int half = (int)Math.Round(Width * RenderScaling / 2);
        Position = new PixelPoint(_trip.Middle.X - half, _trip.Middle.Y - half);
    }

    private void ShowWhileFloating()
    {
        this.ShowWhen(_trip.IsOn && !_hiding.IsHidden);
    }

    private static DogWindowDimensions DogSizeOn(Screen screen)
    {
        PixelSize size = PixelSize.FromSize(new Size(DogSize, DogSize), screen.Scaling);
        return new DogWindowDimensions(size.Width, size.Height);
    }
}
