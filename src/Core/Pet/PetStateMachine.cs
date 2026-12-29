namespace Core.Pet;

public class PetStateMachine
{
    public PetState State { get; private set; } = PetState.Idle;

    public bool IgnoresTouch => State is PetState.Pushing or PetState.NoGravity;

    public bool IsOffTheGround => State is PetState.Dragged or PetState.Falling or PetState.NoGravity;

    public bool IsHeldAfloat { get; set; }

    public bool IsInYourHand => State == PetState.Dragged || IsHeldAfloat;

    public event Action<PetState>? Entered;

    public void Handle(PetEvent petEvent)
    {
        PetState next = (State, petEvent) switch
        {
            (_, PetEvent.DragStarted) when !IgnoresTouch => PetState.Dragged,
            (PetState.Idle or PetState.Dragged or PetState.Tugging, PetEvent.Dropped) => PetState.Falling,
            (PetState.Falling, PetEvent.Landed) => PetState.Idle,
            (PetState.Idle, PetEvent.WanderDue) => PetState.Walk,
            (PetState.Walk, PetEvent.Arrived) => PetState.Idle,
            (PetState.Idle, PetEvent.FoodServed) => PetState.Feeding,
            (PetState.Feeding, PetEvent.PushStarted) => PetState.Pushing,
            (PetState.Pushing, PetEvent.MealDone) => PetState.Idle,
            (PetState.Idle, PetEvent.ChaseStarted) => PetState.Fetching,
            (PetState.Fetching, PetEvent.FetchDone) => PetState.Idle,
            (PetState.Idle, PetEvent.PettingStarted) => PetState.BeingPetted,
            (PetState.BeingPetted, PetEvent.PettingDone) => PetState.Idle,
            (PetState.Idle, PetEvent.ThrowWaitStarted) => PetState.WaitingForThrow,
            (PetState.WaitingForThrow, PetEvent.ThrowWaitDone) => PetState.Idle,
            (PetState.Idle, PetEvent.RestStarted) => PetState.Resting,
            (PetState.Resting, PetEvent.FellAsleep) => PetState.Sleeping,
            (PetState.Resting or PetState.Sleeping, PetEvent.RestDone) => PetState.Idle,
            (PetState.Idle, PetEvent.BoneTripStarted) => PetState.FetchingBone,
            (PetState.Idle or PetState.FetchingBone, PetEvent.BoneFound) => PetState.WithBone,
            (PetState.WithBone, PetEvent.BoneDone) => PetState.Idle,
            (PetState.Idle, PetEvent.BowlTripStarted) => PetState.FetchingBowl,
            (PetState.Idle or PetState.FetchingBowl, PetEvent.BowlFound) => PetState.WithBowl,
            (PetState.WithBowl, PetEvent.BowlDone) => PetState.Idle,
            (PetState.Idle, PetEvent.TrickStarted) => PetState.DoingTrick,
            (PetState.DoingTrick, PetEvent.TrickDone) => PetState.Idle,
            (PetState.Idle, PetEvent.SnackStarted) => PetState.Snacking,
            (PetState.Snacking, PetEvent.SnackDone) => PetState.Idle,
            (PetState.Idle, PetEvent.RopeFound) => PetState.WithRope,
            (PetState.WithRope, PetEvent.TugStarted) => PetState.Tugging,
            (PetState.Tugging, PetEvent.TugDone) => PetState.WithRope,
            (PetState.WithRope, PetEvent.RopeDone) => PetState.Idle,
            (PetState.Idle, PetEvent.WindowGrabStarted) => PetState.GrabbingWindow,
            (PetState.GrabbingWindow, PetEvent.WindowGrabDone) => PetState.Idle,
            (PetState.Idle, PetEvent.DuckPlayStarted) => PetState.PlayingWithDuck,
            (PetState.PlayingWithDuck, PetEvent.DuckPlayDone) => PetState.Idle,
            (PetState.Dragged, PetEvent.NoGravityStarted) => PetState.NoGravity,
            (PetState.NoGravity, PetEvent.NoGravityDone) => PetState.Falling,
            _ => State,
        };

        if (next != State)
        {
            State = next;
            Entered?.Invoke(next);
        }
    }
}
