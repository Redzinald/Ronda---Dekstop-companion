using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.Attention;
using Core.BoneFetch;
using Core.Clothes;
using Core.DragAndDrop;
using Core.Feeding;
using Core.Ground;
using Core.Hiding;
using Core.Interfaces;
using Core.Pet;
using Core.Petting;
using Core.Play;
using Core.Rest;
using Core.Wander;

namespace App.Views;

public partial class PetWindow : Window
{
    private const double DogLeft = 80;
    private const double DogTop = 32;
    private const double SpriteScale = 2;
    private const string BowlBackFile = "bowl_food_back.png";
    private const string BowlFrontFile = "bowl_food_front.png";

    private readonly GrabAndDrop _grabAndDrop;
    private readonly Wandering _wandering;
    private readonly Feeding _feeding;
    private readonly Stroking _stroking;
    private readonly Resting _resting;
    private readonly BallPlay _ballPlay;
    private readonly Fetch _fetch;
    private readonly ThrowWait _throwWait;
    private readonly BallPutAway _ballPutAway;
    private readonly BoneTrip _boneTrip;
    private readonly Tiredness _tiredness;
    private readonly ComingToYou _comingToYou;
    private readonly Turning _turning;
    private readonly ClipPlayer _player;
    private readonly RefreshLoop _refreshLoop;
    private readonly SpriteLoader _sprites;
    private readonly DogDresser _dresser;
    private readonly Wardrobe _wardrobe;
    private readonly FullscreenHiding _hiding;
    private readonly IMouseCursor _cursor;
    private readonly FrameTicker _frameTicker;
    private double _shift;
    private Facing _shownFacing;

    public PetWindow(GrabAndDrop grabAndDrop, Wandering wandering, Feeding feeding, Stroking stroking, Resting resting, BallPlay ballPlay, Fetch fetch, ThrowWait throwWait, BallPutAway ballPutAway, BoneTrip boneTrip, Tiredness tiredness, ComingToYou comingToYou, Turning turning, ClipPlayer player, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher, FullscreenWatcher fullscreenWatcher, PettingWatcher pettingWatcher, FullscreenHiding hiding, SpriteLoader sprites, ClothesLoader clothes, DogDresser dresser, Wardrobe wardrobe, FrameTicker frameTicker, IMouseCursor cursor)
    {
        InitializeComponent();

        _grabAndDrop = grabAndDrop;
        _wandering = wandering;
        _feeding = feeding;
        _stroking = stroking;
        _resting = resting;
        _ballPlay = ballPlay;
        _fetch = fetch;
        _throwWait = throwWait;
        _ballPutAway = ballPutAway;
        _boneTrip = boneTrip;
        _tiredness = tiredness;
        _comingToYou = comingToYou;
        _turning = turning;
        _player = player;
        _refreshLoop = refreshLoop;
        _sprites = sprites;
        _dresser = dresser;
        _wardrobe = wardrobe;
        _hiding = hiding;
        _cursor = cursor;
        _frameTicker = frameTicker;
        BowlFront.Source = _sprites.PropFrameOf(BowlFrontFile, 0, SpriteFacts.BowlWidth);
        ShowFrame();
        _player.ClipReplaced += ShowFrame;
        _wardrobe.Changed += ShowDog;
        Opened += DropOnFirstOpen;
        clickThroughWatcher.Watch(this, mouse =>
            _sprites.ShapeOf(_player.CurrentClip, _player.CurrentFrame).CatchesMouse(mouse, DogPosition, DogDimensions, _turning.Facing, _grabAndDrop.IsPressed)
            || Dog.Look?.Outfit.CatchesMouse(mouse, DogPosition, DogDimensions, _turning.Facing, clothes.ShapeOf) == true);
        alwaysOnTopWatcher.Watch(this, WindowLayer.Pet);
        fullscreenWatcher.Watch(this, () => DogDimensions.CenterOf(DogPosition));
        pettingWatcher.Watch(() => DogPosition, () => DogDimensions);
    }

    public Coordinates DogPosition => new(Position.X + DogMargin + DogDimensions.ToScreen(_shift), Position.Y + HeadRoom);

    public DogWindowDimensions DogDimensions
    {
        get
        {
            PixelSize size = PixelSize.FromSize(new Size(Dog.Width, Dog.Height), RenderScaling);
            return new(size.Width, size.Height);
        }
    }

    public Screen? DogScreen
    {
        get
        {
            int width = PixelSize.FromSize(ClientSize, RenderScaling).Width;
            return Screens.ScreenFromBounds(new PixelRect(Position.X, DogPosition.Y, width, DogDimensions.Height)) ?? Screens.ScreenFromWindow(this);
        }
    }

    private int HeadRoom => (int)Math.Round(DogTop * RenderScaling);

    private int DogMargin => (int)Math.Round(DogLeft * RenderScaling);

    private void MoveDogTo(Coordinates dog)
    {
        _shift = _feeding.Shift;
        Position = new PixelPoint(dog.X - DogMargin - DogDimensions.ToScreen(_shift), dog.Y - HeadRoom);
        Canvas.SetLeft(Dog, DogLeft + (SpriteScale * _shift));
    }

    private void NextFrame()
    {
        Screen? screen = DogScreen;
        if (screen is not null)
        {
            SpaceWithoutTaskbar workArea = screen.ToSpaceWithoutTaskbar();
            List<SpaceWithoutTaskbar> everyWorkArea = [.. Screens.All.Select(each => each.ToSpaceWithoutTaskbar())];
            List<SpaceWithoutTaskbar> workAreas = _hiding.WithoutFullscreen(everyWorkArea);
            Coordinates dog = _feeding.Step(DogPosition, workArea, DogDimensions);
            _stroking.Step();
            _resting.Step();
            _ballPlay.Step(dog, workArea, DogDimensions);
            dog = _fetch.Step(dog, workArea, workAreas, DogDimensions);
            _throwWait.Step(dog, workArea, workAreas, DogDimensions);
            _ballPutAway.Step();
            dog = _boneTrip.Step(dog, workArea, everyWorkArea, DogDimensions);
            _tiredness.Step();
            dog = _wandering.Step(dog, workArea, workAreas, DogDimensions);
            _comingToYou.Step(dog, workArea, DogDimensions);
            MoveDogTo(dog);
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
            Screen? screen = cursor is null ? null : Screens.ScreenFromPoint(cursor.ToPixelPoint()) ?? DogScreen;
            if (cursor is not null && screen is not null)
            {
                MoveDogTo(_grabAndDrop.Hold(cursor, DogPosition, screen.ToSpaceWithoutTaskbar(), DogDimensions));
                if (_turning.Facing != _shownFacing)
                {
                    ShowDog();
                }
            }

            return true;
        }

        Screen? fallScreen = DogScreen;
        if (!_grabAndDrop.IsFalling || fallScreen is null)
        {
            return false;
        }

        MoveDogTo(_grabAndDrop.FallStep(fallScreen.ToSpaceWithoutTaskbar(), DogDimensions));
        return _grabAndDrop.IsFalling;
    }

    private void ShowFrame()
    {
        ShowDog();
        ShowBowl(_feeding.Bowl);
    }

    private void ShowDog()
    {
        _shownFacing = _turning.Facing;
        Dog.Look = _dresser.LookOf(_player.CurrentClip, _player.CurrentFrame, _shownFacing, _wardrobe.Worn);
        Dog.ShowFacing(_shownFacing);
    }

    private void ShowBowl(BowlLook? bowl)
    {
        BowlBack.IsVisible = bowl is not null;
        BowlFront.IsVisible = bowl is not null;
        if (bowl is null)
        {
            return;
        }

        double left = DogLeft + (SpriteScale * (_shift + bowl.LeftInFrame(_turning.Facing)));
        double top = DogTop + (SpriteScale * bowl.Y);
        BowlBack.Source = _sprites.PropFrameOf(BowlBackFile, bowl.FoodState, SpriteFacts.BowlWidth);
        foreach (Image layer in new[] { BowlBack, BowlFront })
        {
            Canvas.SetLeft(layer, left);
            Canvas.SetTop(layer, top);
            layer.ShowFacing(_turning.Facing);
        }
    }
}
