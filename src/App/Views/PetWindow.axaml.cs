using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform;

using App.Extensions;
using App.Services;

using Core.Animation;
using Core.BoneFetch;
using Core.Clothes;
using Core.DragAndDrop;
using Core.Duck;
using Core.Feeding;
using Core.Ground;
using Core.Interfaces;
using Core.NoGravity;
using Core.Pet;
using Core.Presents;
using Core.Rope;
using Core.Snacks;
using Core.Tricks;

namespace App.Views;

public partial class PetWindow : Window
{
    private const double DogLeft = 80;
    private const double DogTop = 32;
    private const double SpriteScale = 2;
    private const string BowlBackFile = "bowl_food_back.png";
    private const string BowlFrontFile = "bowl_food_front.png";
    private const string EmptyBowlBackFile = "empty_bowl_back.png";
    private const string EmptyBowlFrontFile = "empty_bowl_front.png";
    private const string ParcelFile = "parcel.png";

    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);
    private static readonly Cursor NoCursor = new(StandardCursorType.None);

    private readonly GrabAndDrop _grabAndDrop;
    private readonly FrameSteps _steps;
    private readonly NoGravityTrip _noGravity;
    private readonly Feeding _feeding;
    private readonly BoneSpot _boneSpot;
    private readonly RopeTrip _rope;
    private readonly TugRope _tugRope;
    private readonly DuckSpot _duckSpot;
    private readonly SqueakyDuck _duck;
    private readonly HighFive _highFive;
    private readonly Kissing _kissing;
    private readonly SnackOffer _snackOffer;
    private readonly Turning _turning;
    private readonly ClipPlayer _player;
    private readonly RefreshLoop _refreshLoop;
    private readonly SpriteLoader _sprites;
    private readonly ClothesLoader _clothes;
    private readonly DogDresser _dresser;
    private readonly Wardrobe _wardrobe;
    private readonly IMouseCursor _cursor;
    private readonly FrameTicker _frameTicker;
    private double _shift;
    private Facing _shownFacing;
    private bool _isDogElsewhere;

    public PetWindow(GrabAndDrop grabAndDrop, FrameSteps steps, NoGravityTrip noGravity, Feeding feeding, BoneSpot boneSpot, RopeTrip rope, TugRope tugRope, TugOfWar tug, DuckSpot duckSpot, SqueakyDuck duck, HighFive highFive, Kissing kissing, TrickSign trickSign, SnackOffer snackOffer, Turning turning, ClipPlayer player, RefreshLoop refreshLoop, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher, FullscreenWatcher fullscreenWatcher, PettingWatcher pettingWatcher, SpriteLoader sprites, ClothesLoader clothes, DogDresser dresser, Wardrobe wardrobe, CoatChoice coat, FrameTicker frameTicker, IMouseCursor cursor)
    {
        InitializeComponent();

        _grabAndDrop = grabAndDrop;
        _steps = steps;
        _noGravity = noGravity;
        _feeding = feeding;
        _boneSpot = boneSpot;
        _rope = rope;
        _tugRope = tugRope;
        _duckSpot = duckSpot;
        _duck = duck;
        _highFive = highFive;
        _kissing = kissing;
        _snackOffer = snackOffer;
        _turning = turning;
        _player = player;
        _refreshLoop = refreshLoop;
        _sprites = sprites;
        _clothes = clothes;
        _dresser = dresser;
        _wardrobe = wardrobe;
        _cursor = cursor;
        _frameTicker = frameTicker;
        Parcel.Source = _sprites.PropFrameOf(ParcelFile, 0, SpriteFacts.ParcelSize);
        ShowFrame();
        _player.ClipReplaced += ShowFrame;
        _player.LoopSwapped += ShowFrame;
        _wardrobe.Changed += ShowDog;
        coat.Changed += ShowDog;
        trickSign.Changed += () => Canvas.SetTop(Dog, DogTop - (SpriteScale * trickSign.Hop));
        Opened += DropOnFirstOpen;
        tug.HeMoved += MoveDogTo;
        Deactivated += (_, _) => _rope.LetGo();
        clickThroughWatcher.Watch(this, CatchesMouse);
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

    public bool CatchesMouse(Coordinates mouse)
    {
        return !_isDogElsewhere
            && !_kissing.IsAtTheScreen
            && (_rope.IsInHand
            || _rope.IsLyingUnder(mouse)
            || _duck.IsPressed
            || _duckSpot.IsOnDuck(mouse, DogPosition, DogDimensions)
            || _sprites.ShapeOf(_player.CurrentClip, _player.CurrentFrame).CatchesMouse(mouse, DogPosition, DogDimensions, _turning.Facing, _grabAndDrop.IsPressed)
            || Dog.Look?.Outfit.CatchesMouse(mouse, DogPosition, DogDimensions, _turning.Facing, _clothes.ShapeOf) == true
            || _boneSpot.IsOnParcel(mouse, DogPosition, DogDimensions)
            || _highFive.CatchesMouse(mouse, DogPosition, DogDimensions));
    }

    public void HideTheDog()
    {
        _isDogElsewhere = true;
        ShowDog();
    }

    public void ShowTheDogFalling()
    {
        _isDogElsewhere = false;
        ShowDog();
        StartMoving();
    }

    public void MoveDogTo(Coordinates dog)
    {
        _shift = _feeding.Shift;
        Position = new PixelPoint(dog.X - DogMargin - DogDimensions.ToScreen(_shift), dog.Y - HeadRoom);
        Canvas.SetLeft(Dog, DogLeft + (SpriteScale * _shift));
        _tugRope.MoveWithHim(dog);
    }

    private void NextFrame()
    {
        Screen? screen = DogScreen;
        if (screen is not null)
        {
            List<SpaceWithoutTaskbar> everyWorkArea = [.. Screens.All.Select(each => each.ToSpaceWithoutTaskbar())];
            MoveDogTo(_steps.Step(DogPosition, screen.ToSpaceWithoutTaskbar(), everyWorkArea, DogDimensions));
        }

        ShowFrame();
        if (_grabAndDrop.IsFalling)
        {
            StartMoving();
        }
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
        if (fallScreen is not null)
        {
            _noGravity.StartIfDue(DogPosition, fallScreen.ToSpaceWithoutTaskbar(), DogDimensions);
        }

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
        ShowParcel(_boneSpot.Parcel);
        ShowBowl(_feeding.Bowl);
        ShowHandSpot(_highFive.HandSpot);
        Dog.Cursor = _rope.IsInHand ? NoCursor : HandCursor;
    }

    private void ShowDog()
    {
        _shownFacing = _turning.Facing;
        Dog.IsVisible = !_kissing.IsAtTheScreen && !_isDogElsewhere;
        if (!Dog.IsVisible)
        {
            return;
        }

        Dog.Look = _dresser.LookOf(_player.CurrentClip, _player.CurrentFrame, _shownFacing, _wardrobe.Worn);
        Dog.ShowFacing(_shownFacing);
    }

    private void ShowParcel(ParcelLook? parcel)
    {
        Parcel.IsVisible = parcel is not null;
        if (parcel is not null)
        {
            Canvas.SetLeft(Parcel, DogLeft + (SpriteScale * parcel.LeftInFrame(_turning.Facing)));
            Canvas.SetTop(Parcel, DogTop + (SpriteScale * parcel.Y));
        }
    }

    private void ShowHandSpot(HandSpot? spot)
    {
        HandSpot.IsVisible = spot is not null;
        if (spot is not null)
        {
            HandSpot.Width = SpriteScale * spot.Size;
            HandSpot.Height = SpriteScale * spot.Size;
            Canvas.SetLeft(HandSpot, DogLeft + (SpriteScale * spot.Left));
            Canvas.SetTop(HandSpot, DogTop + (SpriteScale * spot.Top));
        }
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
        BowlBack.Source = bowl.EmptyPicture is { } back
            ? _sprites.PropFrameOf(EmptyBowlBackFile, back, bowl.Width)
            : _sprites.PropFrameOf(BowlBackFile, bowl.FoodState, bowl.Width);
        BowlFront.Source = bowl.EmptyPicture is { } front
            ? _sprites.PropFrameOf(EmptyBowlFrontFile, front, bowl.Width)
            : _sprites.PropFrameOf(BowlFrontFile, 0, bowl.Width);
        foreach (Image layer in new[] { BowlBack, BowlFront })
        {
            layer.Width = SpriteScale * bowl.Width;
            layer.Height = SpriteScale * bowl.Height;
            Canvas.SetLeft(layer, left);
            Canvas.SetTop(layer, top);
            layer.ShowFacing(_turning.Facing);
        }
    }
}
