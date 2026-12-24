using Avalonia.Controls;
using Avalonia.Media.Imaging;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.ClothesCollect;
using Core.Hiding;

namespace App.Views;

public partial class ClothesCollectWindow : Window
{
    private readonly ClothesShow _show;
    private readonly FullscreenHiding _hiding;
    private readonly RefreshLoop _refreshLoop;
    private readonly ClothesLoader _clothes;
    private readonly Bitmap _back = AssetFiles.OpenBitmap("Sprites/clothes_collect/back.png");
    private readonly Bitmap _front = AssetFiles.OpenBitmap("Sprites/clothes_collect/front.png");
    private ClothesShowLook? _drawn;

    public ClothesCollectWindow(ClothesShow show, FullscreenHiding hiding, RefreshLoop refreshLoop, ClothesLoader clothes, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher)
    {
        InitializeComponent();

        _show = show;
        _hiding = hiding;
        _refreshLoop = refreshLoop;
        _clothes = clothes;
        DrawLight(0);
        _show.Started += Play;
        clickThroughWatcher.Watch(this, _ => false);
        alwaysOnTopWatcher.Watch(this, WindowLayer.Clothes);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => _show.Step() is null);
    }

    private void Play()
    {
        ShowFrame();
        _refreshLoop.Run(ShowFrame);
    }

    private bool ShowFrame()
    {
        ClothesShowLook? look = _show.Step();
        if (look is not null)
        {
            Draw(look);
            Position = look.Position.ToPixelPoint();
        }

        this.ShowWhen(look is not null && !_hiding.Covers(look.PieceCenter));
        return look is not null;
    }

    private void Draw(ClothesShowLook look)
    {
        if (look.Item != _drawn?.Item || look.Frame != _drawn.Frame)
        {
            DrawLight(look.Frame);
            PieceImage.Source = _clothes.PictureOf($"clothes_collect/{look.Item.Piece}.png", look.Item)
                .FrameInRows(look.Frame, SpriteFacts.ClothesShowColumns, SpriteFacts.ClothesShowPieceSize, SpriteFacts.ClothesShowPieceSize);
            _drawn = look;
        }
    }

    private void DrawLight(int frame)
    {
        BackImage.Source = LightOf(_back, frame);
        FrontImage.Source = LightOf(_front, frame);
    }

    private static CroppedBitmap LightOf(Bitmap picture, int frame)
    {
        return picture.FrameInRows(frame, SpriteFacts.ClothesShowColumns, SpriteFacts.ClothesShowWidth, SpriteFacts.ClothesShowHeight);
    }
}
