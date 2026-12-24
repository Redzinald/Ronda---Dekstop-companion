using Avalonia;
using Avalonia.Controls;

using App.Extensions;
using App.Services;

using Core.Pet;
using Core.Snacks;

namespace App.Views;

public partial class SnackWindow : Window
{
    private readonly Biscuit _biscuit;
    private readonly RefreshLoop _refreshLoop;

    public SnackWindow(Biscuit biscuit, RefreshLoop refreshLoop, AlwaysOnTopWatcher alwaysOnTopWatcher)
    {
        InitializeComponent();

        _biscuit = biscuit;
        _refreshLoop = refreshLoop;
        _biscuit.Changed += ShowOrHide;
        alwaysOnTopWatcher.Watch(this, WindowLayer.Snack);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => !_biscuit.IsOut);
    }

    private void ShowOrHide()
    {
        if (FollowOneFrame())
        {
            _refreshLoop.Run(FollowOneFrame);
        }
    }

    private bool FollowOneFrame()
    {
        if (_biscuit.IsOut)
        {
            PixelSize size = PixelSize.FromSize(new Size(Width, Height), RenderScaling);
            Position = (_biscuit.Follow() - new Coordinates(size.Width / 2, size.Height / 2)).ToPixelPoint();
        }

        this.ShowWhen(_biscuit.IsOut);
        return _biscuit.IsOut;
    }
}
