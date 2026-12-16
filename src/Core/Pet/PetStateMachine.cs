namespace Core.Pet;

public class PetStateMachine
{
    public PetState State { get; private set; } = PetState.Idle;

    public event Action<PetState>? Entered;

    public void Handle(PetEvent petEvent)
    {
        PetState next = (State, petEvent) switch
        {
            (_, PetEvent.DragStarted) => PetState.Dragged,
            (PetState.Idle or PetState.Dragged, PetEvent.Dropped) => PetState.Falling,
            (PetState.Falling, PetEvent.Landed) => PetState.Idle,
            (PetState.Idle, PetEvent.WanderDue) => PetState.Walk,
            (PetState.Walk, PetEvent.Arrived) => PetState.Idle,
            _ => State,
        };

        if (next != State)
        {
            State = next;
            Entered?.Invoke(next);
        }
    }
}
