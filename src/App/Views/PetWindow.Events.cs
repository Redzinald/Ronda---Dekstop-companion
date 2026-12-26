using Avalonia.Input;

using Core.Pet;

namespace App.Views;

public partial class PetWindow
{
    private void DropOnFirstOpen(object? sender, EventArgs e)
    {
        Opened -= DropOnFirstOpen;
        Position = Position.WithY(Position.Y - (HeadRoom / 2));
        _grabAndDrop.Drop(DogPosition);
        _frameTicker.Start(NextFrame);
        StartMoving();
    }

    private void OnDogPressed(object? sender, PointerPressedEventArgs e)
    {
        Coordinates? cursor = _cursor.GetPosition();
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && cursor is not null)
        {
            _grabAndDrop.Press(cursor, DogPosition, DogDimensions);
            e.Pointer.Capture(Dog);
            StartMoving();
        }
        else if (e.GetCurrentPoint(this).Properties.PointerUpdateKind == PointerUpdateKind.RightButtonPressed)
        {
            _snackOffer.Accept();
        }
    }

    private void OnDogReleased(object? sender, PointerReleasedEventArgs e)
    {
        e.Pointer.Capture(null);
    }

    private void OnDogCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        _grabAndDrop.Release(DogPosition);
        StartMoving();
    }
}
