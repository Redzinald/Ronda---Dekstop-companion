using Core.DragAndDrop;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Settings;

namespace Core.Petting;

public class CursorPetting(Stroking stroking, PetStateMachine pet, PetMenu menu, GrabAndDrop grabAndDrop, FullscreenHiding hiding, Turning turning, TimeProvider time, RondaSettings settings)
{
    private readonly CursorRub _rub = new(time, settings);

    public void CursorAt(Coordinates cursor, Coordinates dog, DogWindowDimensions window)
    {
        bool keepsItUp = stroking.RubbingKeepsItUp;
        bool starts = pet.State == PetState.Idle && !menu.IsOpen && !stroking.IsAsked;
        if ((!keepsItUp && !starts) || grabAndDrop.IsPressed || hiding.IsHidden)
        {
            _rub.Forget();
            return;
        }

        if (!_rub.Track(cursor, dog, window, turning.Facing))
        {
            return;
        }

        if (keepsItUp)
        {
            stroking.KeepUp();
        }
        else
        {
            _rub.Forget();
            stroking.PetByCursor();
        }
    }
}
