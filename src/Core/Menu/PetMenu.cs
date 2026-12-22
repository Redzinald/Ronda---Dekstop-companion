using Core.DragAndDrop;
using Core.Pet;
using Core.Settings;

namespace Core.Menu;

public class PetMenu
{
    private readonly RondaSettings _settings;
    private double _progress;

    public PetMenu(GrabAndDrop grabAndDrop, PetStateMachine pet, RondaSettings settings)
    {
        _settings = settings;

        grabAndDrop.Clicked += Toggle;
        pet.Entered += state =>
        {
            if (state == PetState.Dragged && settings.CloseMenuOnDrag)
            {
                Close();
            }
        };
    }

    public bool IsOpen { get; private set; }

    public bool IsPopping => IsOpen ? _progress < 1 : _progress > 0;

    public bool IsHidden => !IsOpen && _progress <= 0;

    public event Action? Opened;

    public event Action? Closed;

    public void Open()
    {
        if (!IsOpen)
        {
            IsOpen = true;
            Opened?.Invoke();
        }
    }

    public void Close()
    {
        if (IsOpen)
        {
            IsOpen = false;
            Closed?.Invoke();
        }
    }

    public void CloseAtOnce()
    {
        _progress = 0;
        Close();
    }

    public PopLook Advance(TimeSpan sinceLastFrame)
    {
        TimeSpan step = sinceLastFrame < _settings.MenuPopLongestFrame ? sinceLastFrame : _settings.MenuPopLongestFrame;
        _progress = IsOpen
            ? Math.Min(1, _progress + (step / _settings.MenuPopIn))
            : Math.Max(0, _progress - (step / _settings.MenuPopOut));

        double eased = _settings.MenuPopEasing.Ease(_progress);
        double startScale = _settings.MenuPopStartScale;
        return new PopLook(startScale + ((1 - startScale) * eased), Math.Clamp(eased, 0, 1));
    }

    private void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }
}
