using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

using App.Extensions;
using App.Services;
using App.ViewModels;

using Core.Menu;

namespace App.Views;

public partial class MenuWindow : Window
{
    private const int OffScreen = -32000;

    private readonly PetMenu _menu;
    private readonly MenuViewModel _viewModel;
    private readonly PetWindow _pet;
    private bool _isAnimating;
    private TimeSpan? _lastFrame;

    public MenuWindow(PetMenu menu, MenuViewModel viewModel, PetWindow pet, ClickThroughWatcher clickThroughWatcher)
    {
        InitializeComponent();
        DataContext = viewModel;
        Width = MenuLayout.WindowWidth;
        Height = MenuLayout.WindowHeight;
        Canvas.SetLeft(Card, MenuLayout.WindowMargin);
        Canvas.SetTop(Card, MenuLayout.WindowMargin);

        _menu = menu;
        _viewModel = viewModel;
        _pet = pet;
        _menu.Opened += PopIn;
        _menu.Closed += Animate;
        _pet.PositionChanged += (_, _) =>
        {
            if (_menu.IsOpen)
            {
                MoveNextToPet();
            }
        };
        clickThroughWatcher.Watch(this, viewModel.CatchesMouse);
    }

    public void RenderOnceOffScreen()
    {
        Position = new PixelPoint(OffScreen, OffScreen);
        Show();
        RequestAnimationFrame(_ => RequestAnimationFrame(_ =>
        {
            if (_menu.IsHidden)
            {
                Hide();
            }
        }));
    }

    private void PopIn()
    {
        MoveNextToPet();
        _viewModel.ShowPop(TimeSpan.Zero);
        Show();
        Activate();
        Animate();
    }

    private void MoveNextToPet()
    {
        Screen? screen = Screens.ScreenFromWindow(_pet);
        if (screen is not null)
        {
            Position = _viewModel.Place(_pet.Position.ToCoordinates(), _pet.Dimensions(), screen.ToSpaceWithoutTaskbar(), _pet.RenderScaling).ToPixelPoint();
        }
    }

    private void Animate()
    {
        if (!_isAnimating)
        {
            _isAnimating = true;
            _lastFrame = null;
            RequestAnimationFrame(NextPopFrame);
        }
    }

    private void NextPopFrame(TimeSpan now)
    {
        _viewModel.ShowPop(now - (_lastFrame ?? now));
        _lastFrame = now;
        if (_menu.IsPopping)
        {
            RequestAnimationFrame(NextPopFrame);
            return;
        }

        _isAnimating = false;
        if (_menu.IsHidden)
        {
            Hide();
        }
    }
}
