using Avalonia.Controls;
using Avalonia.Input;

namespace App.Views;

public partial class NoGravityWindow
{
    private void OnDogPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && _cursor.GetPosition() is { } cursor)
        {
            _trip.Press(cursor);
            e.Pointer.Capture(Reach);
        }
    }

    private void OnDogReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
    }

    private void OnDogCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _trip.Release();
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
