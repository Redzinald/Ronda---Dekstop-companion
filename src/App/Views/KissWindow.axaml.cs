using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

using App.Controls;
using App.Extensions;
using App.Services;

using Core.Animation;
using Core.Clothes;
using Core.Pet;
using Core.Tricks;

namespace App.Views;

public partial class KissWindow : Window
{
    private readonly KissShow _show;
    private readonly KissPictures _pictures;
    private readonly PetWindow _pet;
    private readonly Turning _turning;
    private readonly Wardrobe _wardrobe;
    private Screen? _covered;

    public KissWindow(KissShow show, KissPictures pictures, ClipPlayer player, PetWindow pet, Turning turning, Wardrobe wardrobe, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher)
    {
        InitializeComponent();

        _show = show;
        _pictures = pictures;
        _pet = pet;
        _turning = turning;
        _wardrobe = wardrobe;
        player.FrameStarted += ShowFrame;
        ScalingChanged += (_, _) => Cover();
        clickThroughWatcher.Watch(this, _ => false);
        alwaysOnTopWatcher.Watch(this, WindowLayer.Kiss);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => _covered is null);
    }

    private void ShowFrame(string clip, int clipFrame)
    {
        if (clip == ClipNames.KissTurn && clipFrame == 0)
        {
            GetReady();
        }
        else if (_covered is not null && clip != ClipNames.KissTurn)
        {
            Draw(_covered, _show.FrameOf(clip, clipFrame));
        }
    }

    private void GetReady()
    {
        _covered = _pet.DogScreen;
        foreach (KissPicture picture in _show.PicturesFor(_wardrobe.Worn, _turning.Facing))
        {
            _ = _pictures.Of(picture);
        }

        Cover();
        this.ShowWhen(_covered is not null);
        Cover();
    }

    private void Cover()
    {
        if (_covered is not null)
        {
            Position = _covered.Bounds.Position;
            Width = _covered.Bounds.Width / _covered.Scaling;
            Height = _covered.Bounds.Height / _covered.Scaling;
        }
    }

    private void Draw(Screen screen, int? frame)
    {
        if (frame is null)
        {
            _covered = null;
            Kiss.Look = null;
            this.HideOnceRendered(() => _covered is null);
            return;
        }

        KissPlace place = new(screen.ToMonitorBounds(), _pet.DogPosition, _pet.DogDimensions, _turning.Facing);
        Kiss.Look = new KissLook(_show.DrawsAt(frame.Value, _wardrobe.Worn, place), _pictures, screen.Scaling);
    }
}
