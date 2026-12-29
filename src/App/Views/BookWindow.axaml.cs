using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

using App.Extensions;
using App.Services;

using Core.Interfaces;
using Core.Pet;
using Core.Rulebook;

namespace App.Views;

public partial class BookWindow : Window
{
    private readonly BookShow _show;
    private readonly BookPainter _painter;
    private readonly PetWindow _pet;
    private readonly RefreshLoop _refreshLoop;
    private readonly IMouseCursor _cursor;
    private BookPictures? _pictures;
    private BookLook? _drawn;
    private Point? _heldAt;

    public BookWindow(BookShow show, BookPainter painter, PetWindow pet, RefreshLoop refreshLoop, IMouseCursor cursor, ClickThroughWatcher clickThroughWatcher, AlwaysOnTopWatcher alwaysOnTopWatcher)
    {
        InitializeComponent();
        Width = BookLayout.WindowWidth;
        Height = BookLayout.WindowHeight;

        _show = show;
        _painter = painter;
        _pet = pet;
        _refreshLoop = refreshLoop;
        _cursor = cursor;
        _show.Opened += DropBook;
        clickThroughWatcher.Watch(this, CatchesMouse);
        alwaysOnTopWatcher.Watch(this, WindowLayer.Book);
    }

    public void RenderOnceOffScreen()
    {
        this.RenderOffScreenThenHide(() => !_show.IsOpen);
    }

    private async void DropBook()
    {
        if (_pet.DogScreen is { } screen)
        {
            Position = BookLayout.WindowCorner(screen.ToSpaceWithoutTaskbar(), screen.Scaling).ToPixelPoint();
        }

        Show();
        Activate();
        _refreshLoop.Run(ShowFrame);
        _pictures = await BookPictures.LoadAsync();
        _show.PicturesAreReady();
    }

    private bool ShowFrame()
    {
        bool isMoving = _show.Advance();
        BookLook? look = _show.Look;
        if (look?.Part != _drawn?.Part || look?.Frame != _drawn?.Frame || look?.Page != _drawn?.Page)
        {
            _drawn = look;
            Book.Show(_painter, _pictures, look);
        }

        if (look is null)
        {
            Hide();
            _pictures?.Dispose();
            _pictures = null;
        }

        return isMoving;
    }

    private void Do(BookCommand command)
    {
        _show.Do(command);
        _refreshLoop.Run(ShowFrame);
    }

    private void MoveWithCursor(Point heldAt)
    {
        if (_cursor.GetPosition() is { } cursor)
        {
            Position = BookLayout.WindowCornerWhenHeld(cursor, heldAt.X, heldAt.Y, RenderScaling).ToPixelPoint();
        }
    }

    private bool IsOnTheBook(Point point)
    {
        return _show.CatchesClicks && BookLayout.IsOnTheOpenBook(point.X, point.Y);
    }

    private bool CatchesMouse(Coordinates cursor)
    {
        Point point = this.PointToClient(cursor.ToPixelPoint());
        return _heldAt is not null || IsOnTheBook(point);
    }
}
