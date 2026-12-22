using Core.Ground;
using Core.Interfaces;
using Core.Menu;
using Core.Pet;

namespace Core.Hiding;

public class FullscreenHiding(IForegroundApp foreground, PetStateMachine pet, PetMenu menu)
{
    private MonitorBounds? _fullscreen;

    public bool IsHidden { get; private set; }

    public event Action? Changed;

    public void Check(Coordinates ronda)
    {
        MonitorBounds? fullscreen = foreground.FullscreenMonitor;
        bool hide = pet.State != PetState.Dragged && fullscreen is not null && fullscreen.Contains(ronda);
        if (hide == IsHidden && fullscreen == _fullscreen)
        {
            return;
        }

        if (hide && !IsHidden)
        {
            menu.CloseAtOnce();
        }

        _fullscreen = fullscreen;
        IsHidden = hide;
        Changed?.Invoke();
    }

    public bool Covers(Coordinates point)
    {
        return _fullscreen is not null && _fullscreen.Contains(point);
    }

    public List<SpaceWithoutTaskbar> WithoutFullscreen(IEnumerable<SpaceWithoutTaskbar> workAreas)
    {
        return [.. workAreas.Where(each => !Covers(new Coordinates(each.X + (each.Width / 2), each.Y + (each.Height / 2))))];
    }
}
