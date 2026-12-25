using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

using App.Extensions;
using App.Services;

using Core.Pet;
using Core.Tricks;

namespace App.Views;

public partial class HandWindow : Window
{
    private readonly PawShaking _pawShaking;
    private IPointer? _pointer;

    public HandWindow(PawShaking pawShaking, RefreshLoop refreshLoop, AlwaysOnTopWatcher alwaysOnTopWatcher)
    {
        InitializeComponent();

        _pawShaking = pawShaking;
        _pawShaking.Offered += () => refreshLoop.Run(FollowOneFrame);
        alwaysOnTopWatcher.Watch(this, WindowLayer.Hand);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => !_pawShaking.IsGoingOn);
    }

    private bool FollowOneFrame()
    {
        HandLook? hand = _pawShaking.Follow();
        if (hand is not null)
        {
            OpenHand.IsVisible = !hand.HoldsHisPaw;
            HoldingHand.IsVisible = hand.HoldsHisPaw;
            Hand.ShowFacing(hand.Facing);
            PixelSize size = PixelSize.FromSize(new Size(Width, Height), RenderScaling);
            Position = (hand.At - new Coordinates(size.Width / 2, size.Height / 2)).ToPixelPoint();
        }
        else
        {
            _pointer?.Capture(null);
        }

        this.ShowWhen(hand is not null);
        return _pawShaking.IsGoingOn;
    }
}
