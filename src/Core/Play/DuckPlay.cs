using Core.Pet;
using Core.Settings;

namespace Core.Play;

public class DuckPlay(PetStateMachine pet, TimeProvider time, RondaSettings settings)
{
    private TimeSpan _leftAlone;
    private long _steppedAt = time.GetTimestamp();

    public bool IsHeld { get; set; }

    public bool IsOver => _leftAlone >= settings.DuckPutAwayAfter;

    public void Start()
    {
        IsHeld = false;
        Touch();
    }

    public void Touch()
    {
        _leftAlone = TimeSpan.Zero;
        _steppedAt = time.GetTimestamp();
    }

    public void Step()
    {
        if (IsHeld)
        {
            Touch();
            return;
        }

        long now = time.GetTimestamp();
        if (pet.State == PetState.PlayingWithDuck)
        {
            _leftAlone += time.GetElapsedTime(_steppedAt, now);
        }

        _steppedAt = now;
    }
}
