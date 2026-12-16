using Core.Pet;

namespace Tests.Pet;

public class PetStateMachineTests
{
    private readonly PetStateMachine _pet = new();

    private void Handle(params PetEvent[] events)
    {
        foreach (PetEvent petEvent in events)
        {
            _pet.Handle(petEvent);
        }
    }

    [Fact]
    public void StartsIdle()
    {
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void WalksWhenAWanderIsDueAndStandsIdleOnArrival()
    {
        Handle(PetEvent.WanderDue);
        Assert.Equal(PetState.Walk, _pet.State);

        Handle(PetEvent.Arrived);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void FallsAtLaunchThenStandsIdle()
    {
        Handle(PetEvent.Dropped);
        Assert.Equal(PetState.Falling, _pet.State);

        Handle(PetEvent.Landed);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Theory]
    [InlineData]
    [InlineData(PetEvent.WanderDue)]
    [InlineData(PetEvent.Dropped)]
    public void CanBeDraggedFromAnyState(params PetEvent[] before)
    {
        Handle(before);

        Handle(PetEvent.DragStarted);

        Assert.Equal(PetState.Dragged, _pet.State);
    }

    [Theory]
    [InlineData(PetEvent.DragStarted)]
    [InlineData(PetEvent.DragStarted, PetEvent.Dropped)]
    public void DoesNotWanderWhileHeldOrFalling(params PetEvent[] before)
    {
        Handle(before);
        PetState state = _pet.State;

        Handle(PetEvent.WanderDue);

        Assert.Equal(state, _pet.State);
    }

    [Fact]
    public void TellsWhichStateItEntersOnlyWhenItChanges()
    {
        List<PetState> entered = [];
        _pet.Entered += entered.Add;

        Handle(PetEvent.Arrived, PetEvent.WanderDue, PetEvent.WanderDue, PetEvent.DragStarted);

        PetState[] expected = [PetState.Walk, PetState.Dragged];
        Assert.Equal(expected, entered);
    }
}
