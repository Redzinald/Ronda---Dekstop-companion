using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

using Core.Rulebook;

namespace App.Views;

public partial class BookWindow
{
    private static readonly Cursor HandCursor = new(StandardCursorType.Hand);
    private static readonly Cursor MoveCursor = new(StandardCursorType.SizeAll);

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_heldAt is { } heldAt)
        {
            MoveWithCursor(heldAt);
        }
        else
        {
            Cursor = CommandAt(e) is null ? Cursor.Default : HandCursor;
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (CommandAt(e) is { } command)
        {
            Do(command);
        }
        else if (IsOnTheBook(e.GetPosition(this)))
        {
            _heldAt = e.GetPosition(this);
            Cursor = MoveCursor;
            e.Pointer.Capture(this);
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (e.InitialPressMouseButton == MouseButton.Left)
        {
            LetGo();
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        LetGo();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        BookCommand? command = e.Key switch
        {
            Key.Right => BookCommand.Next,
            Key.Left => BookCommand.Previous,
            Key.Escape => BookCommand.Close,
            _ => null,
        };

        if (command is not null)
        {
            Do(command);
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (e.CloseReason == WindowCloseReason.WindowClosing && !e.IsProgrammatic)
        {
            e.Cancel = true;
            Do(BookCommand.Close);
        }

        base.OnClosing(e);
    }

    private void LetGo()
    {
        if (_heldAt is not null)
        {
            _heldAt = null;
            Cursor = Cursor.Default;
        }
    }

    private BookCommand? CommandAt(PointerEventArgs e)
    {
        Point point = e.GetPosition(this);
        return _show.CommandAt(point.X, point.Y);
    }
}
