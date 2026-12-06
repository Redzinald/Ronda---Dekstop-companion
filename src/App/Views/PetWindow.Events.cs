using Avalonia.Input;

using App.Extensions;

using Core.Pet;

namespace App.Views;

public partial class PetWindow
{
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        _grabAndDrop.Drop(Position.ToCoordinates());
        StartMoving();
    }

    private void OnDogPressed(object? sender, PointerPressedEventArgs e)
    {
        Coordinates? cursor = _cursor.GetPosition();
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && cursor is not null)
        {
            _grabAndDrop.Press(cursor, Position.ToCoordinates(), this.Dimensions());
            e.Pointer.Capture(Dog);
            StartMoving();
        }
    }

    private void OnDogReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
    }

    private void OnDogCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_grabAndDrop.IsHeld)
        {
            _grabAndDrop.Release(Position.ToCoordinates());
            StartMoving();
        }
    }
}
