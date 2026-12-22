using Core.Interfaces;
using Core.Menu;
using Core.Pet;

namespace Core.Hiding;

public class FullscreenHiding(IForegroundApp foreground, PetStateMachine pet, PetMenu menu)
{
    public bool IsHidden { get; private set; }

    public event Action? Changed;

    public void Check()
    {
        bool hide = pet.State != PetState.Dragged && foreground.IsFullscreen;
        if (hide == IsHidden)
        {
            return;
        }

        IsHidden = hide;
        if (hide)
        {
            menu.CloseAtOnce();
        }

        Changed?.Invoke();
    }
}