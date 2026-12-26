using Avalonia.Controls;
using Avalonia.Input;

namespace App.Views;

public partial class DuckWindow
{
    private void OnDuckPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && _cursor.GetPosition() is { } cursor)
        {
            _duck.Press(cursor);
            e.Pointer.Capture(Reach);
        }
    }

    private void OnDuckReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
    }

    private void OnDuckCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _duck.Release();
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
