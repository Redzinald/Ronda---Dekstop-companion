using Core.Pet;
using Core.Settings;

namespace Core.Play;

public class BallPutAway(Ball ball, PetStateMachine pet, TimeProvider time, RondaSettings settings)
{
    private long _lastPlayed = time.GetTimestamp();

    public void Step()
    {
        if (!ball.IsOut || ball.IsMoving || ball.IsHeld || ball.IsWithRonda || pet.State == PetState.Fetching)
        {
            _lastPlayed = time.GetTimestamp();
            return;
        }

        if (time.GetElapsedTime(_lastPlayed) >= settings.BallPutAwayAfter)
        {
            ball.PutAway();
        }
    }
}
