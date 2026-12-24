using Avalonia.Controls;
using Avalonia.Input;

using Core.Pet;

namespace App.Views;

public partial class BallWindow
{
    private void OnBallPressed(object? sender, PointerPressedEventArgs e)
    {
        Coordinates? cursor = _cursor.GetPosition();
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && cursor is not null)
        {
            _ball.Grab(cursor);
            e.Pointer.Capture(BallImage);
            StartMoving();
        }
    }

    private void OnBallReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
    }

    private void OnBallCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _ball.Release();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (e.CloseReason == WindowCloseReason.WindowClosing && !e.IsProgrammatic)
        {
            e.Cancel = true;
        }

        base.OnClosing(e);
    }
}
