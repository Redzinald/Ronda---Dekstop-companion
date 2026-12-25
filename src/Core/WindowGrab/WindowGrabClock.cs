using Core.DragAndDrop;
using Core.Menu;
using Core.Pet;
using Core.Settings;

namespace Core.WindowGrab;

public class WindowGrabClock
{
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private long _lastAttention;
    private long? _lastGrab;
    private long? _lastLook;

    public WindowGrabClock(GrabAndDrop grabAndDrop, PetMenu menu, PetStateMachine pet, TimeProvider time, RondaSettings settings)
    {
        _time = time;
        _settings = settings;
        _lastAttention = time.GetTimestamp();

        grabAndDrop.BoneClicked += NoticeAttention;
        menu.Opened += NoticeAttention;
        menu.Closed += NoticeAttention;
        pet.Entered += state =>
        {
            if (state is PetState.Dragged or PetState.Feeding or PetState.BeingPetted or PetState.Fetching or PetState.WaitingForThrow or PetState.DoingTrick or PetState.Snacking)
            {
                NoticeAttention();
            }
        };
    }

    public bool IsDue => HasPassed(_lastAttention, _settings.WindowGrabAfter)
        && HasPassed(_lastGrab, _settings.WindowGrabEvery)
        && HasPassed(_lastLook, _settings.WindowLookAgainAfter);

    public void Restart()
    {
        _lastGrab = _time.GetTimestamp();
    }

    public void LookAgainLater()
    {
        _lastLook = _time.GetTimestamp();
    }

    private void NoticeAttention()
    {
        _lastAttention = _time.GetTimestamp();
    }

    private bool HasPassed(long? since, TimeSpan wait)
    {
        return since is not { } start || _time.GetElapsedTime(start) >= wait;
    }
}
