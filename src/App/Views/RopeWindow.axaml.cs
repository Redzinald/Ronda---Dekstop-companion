using Avalonia.Controls;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.Pet;
using Core.Rope;

namespace App.Views;

public partial class RopeWindow : Window
{
    private const double SpriteScale = 2;
    private const double HandWidth = 20;
    private const double GripX = 16;
    private const double GripY = 7;

    private readonly TugOfWar _tug;
    private readonly TugRope _rope;
    private readonly RopePainter _painter = new();

    public RopeWindow(TugOfWar tug, TugRope rope, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher)
    {
        InitializeComponent();

        _tug = tug;
        _rope = rope;
        Rope.Source = _painter.Picture;
        _rope.CarriedAlong += () => Position = _rope.TopLeft.ToPixelPoint();
        _rope.CameOut += () => refreshLoop.Run(FollowOneFrame);
        clickThroughWatcher.Watch(this, _ => false);
        alwaysOnTopWatcher.Watch(this, WindowLayer.Rope);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => !_rope.IsOut);
    }

    private bool FollowOneFrame()
    {
        RopeLook? look = _tug.Follow();
        if (look is not null)
        {
            Draw(look);
        }

        this.ShowWhen(look is not null);
        return _rope.IsOut;
    }

    private void Draw(RopeLook look)
    {
        SpritePoint end = look.Points[^1];
        _painter.Paint(look.Points, look.HasKnotAtBothEnds);
        Rope.InvalidateVisual();
        Hand.IsVisible = look.IsInHand;
        Hand.ShowFacing(look.Facing);
        Canvas.SetLeft(Hand, SpriteScale * (end.X - (look.Facing == Facing.Left ? GripX : HandWidth - GripX)));
        Canvas.SetTop(Hand, SpriteScale * (end.Y - GripY));
        Position = look.TopLeft.ToPixelPoint();
    }
}
