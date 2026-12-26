using Avalonia;
using Avalonia.Controls;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.Interfaces;
using Core.Pet;
using Core.Snacks;

namespace App.Views;

public partial class SnackHintWindow : Window
{
    private const string HintFile = "snack_hint.png";
    private const double RightOfCursor = 12;
    private const double BelowCursor = 8;

    private readonly SnackOffer _offer;
    private readonly PetWindow _pet;
    private readonly IMouseCursor _cursor;
    private readonly SpriteLoader _sprites;
    private readonly RefreshLoop _refreshLoop;

    public SnackHintWindow(SnackOffer offer, PetWindow pet, IMouseCursor cursor, SpriteLoader sprites, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher)
    {
        InitializeComponent();

        _offer = offer;
        _pet = pet;
        _cursor = cursor;
        _sprites = sprites;
        _refreshLoop = refreshLoop;
        _offer.Changed += ShowOrHide;
        clickThroughWatcher.Watch(this, _ => false);
        alwaysOnTopWatcher.Watch(this, WindowLayer.SnackHint);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => !_offer.IsOpen);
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
        Coordinates? cursor = _cursor.GetPosition();
        int? frame = _offer.Follow(cursor is not null && _pet.CatchesMouse(cursor));
        if (frame is not null)
        {
            Hint.Source = _sprites.PropFrameOf(HintFile, frame.Value, SpriteFacts.SnackHintWidth);
        }

        if (cursor is not null)
        {
            PixelSize offset = PixelSize.FromSize(new Size(RightOfCursor, BelowCursor), RenderScaling);
            Position = (cursor + new Coordinates(offset.Width, offset.Height)).ToPixelPoint();
        }

        this.ShowWhen(frame is not null && cursor is not null);
        return frame is not null;
    }
}
