using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

using App.Extensions;
using App.Services;

using Core.Animation;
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
    private readonly Turning _turning;
    private readonly ClipPlayer _player;
    private readonly RefreshLoop _refreshLoop;
    private readonly SpriteLoader _sprites;
    private readonly FullscreenHiding _hiding;
    private readonly IMouseCursor _cursor;
    private double _shift;

    public PetWindow(GrabAndDrop grabAndDrop, Wandering wandering, Feeding feeding, Stroking stroking, Resting resting, BallPlay ballPlay, Fetch fetch, ThrowWait throwWait, BallPutAway ballPutAway, Turning turning, ClipPlayer player, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher, FullscreenWatcher fullscreenWatcher, PettingWatcher pettingWatcher, FullscreenHiding hiding, SpriteLoader sprites, FrameTicker frameTicker, IMouseCursor cursor)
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
        _turning = turning;
        _player = player;
        _refreshLoop = refreshLoop;
        _sprites = sprites;
        _hiding = hiding;
        _cursor = cursor;
        BowlFront.Source = _sprites.PropFrameOf(BowlFrontFile, 0, SpriteFacts.BowlWidth);
        ShowFrame();
        _player.ClipReplaced += ShowFrame;
        Opened += DropOnFirstOpen;
        clickThroughWatcher.Watch(this, mouse =>
            _sprites.ShapeOf(_player.CurrentClip, _player.CurrentFrame).CatchesMouse(mouse, DogPosition, DogDimensions, _turning.Facing, _grabAndDrop.IsPressed));
        alwaysOnTopWatcher.Watch(this, WindowLayer.Pet);
        fullscreenWatcher.Watch(this, () => DogDimensions.CenterOf(DogPosition));
        pettingWatcher.Watch(() => DogPosition, () => DogDimensions);
        frameTicker.Start(NextFrame);
    }

    public Coordinates DogPosition => new(Position.X + DogMargin + DogDimensions.ToScreen(_shift), Position.Y);

    public DogWindowDimensions DogDimensions
    {
        get
        {
            PixelSize size = PixelSize.FromSize(new Size(Dog.Width, Dog.Height), RenderScaling);
            return new(size.Width, size.Height);
        }
    }

    private int DogMargin => (int)Math.Round(DogLeft * RenderScaling);

    private void MoveDogTo(Coordinates dog)
    {
        _shift = _feeding.Shift;
        Position = new PixelPoint(dog.X - DogMargin - DogDimensions.ToScreen(_shift), dog.Y);
        Canvas.SetLeft(Dog, DogLeft + (SpriteScale * _shift));
    }

    private void NextFrame()
    {
        Screen? screen = Screens.ScreenFromWindow(this);
        if (screen is not null)
        {
            SpaceWithoutTaskbar workArea = screen.ToSpaceWithoutTaskbar();
            List<SpaceWithoutTaskbar> workAreas = _hiding.WithoutFullscreen(Screens.All.Select(each => each.ToSpaceWithoutTaskbar()));
            Coordinates dog = _feeding.Step(DogPosition, workArea, DogDimensions);
            _stroking.Step();
            _resting.Step();
            _ballPlay.Step(dog, workArea, DogDimensions);
            dog = _fetch.Step(dog, workArea, workAreas, DogDimensions);
            _throwWait.Step(dog, workArea, workAreas, DogDimensions);
            _ballPutAway.Step();
            MoveDogTo(_wandering.Step(dog, workArea, workAreas, DogDimensions));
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
                MoveDogTo(_grabAndDrop.Hold(cursor, DogPosition, screen.ToSpaceWithoutTaskbar(), DogDimensions));
                Dog.ShowFacing(_turning.Facing);
            }

            return true;
        }

        Screen? fallScreen = Screens.ScreenFromWindow(this);
        if (!_grabAndDrop.IsFalling || fallScreen is null)
        {
            return false;
        }

        MoveDogTo(_grabAndDrop.FallStep(fallScreen.ToSpaceWithoutTaskbar(), DogDimensions));
        return _grabAndDrop.IsFalling;
    }

    private void ShowFrame()
    {
        Dog.Source = _sprites.FrameOf(_player.CurrentClip, _player.CurrentFrame);
        Dog.ShowFacing(_turning.Facing);
        ShowBowl(_feeding.Bowl);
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
        double top = SpriteScale * bowl.Y;
        BowlBack.Source = _sprites.PropFrameOf(BowlBackFile, bowl.FoodState, SpriteFacts.BowlWidth);
        foreach (Image layer in new[] { BowlBack, BowlFront })
        {
            Canvas.SetLeft(layer, left);
            Canvas.SetTop(layer, top);
            layer.ShowFacing(_turning.Facing);
        }
    }
}
