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
    public void EatsWhenFoodIsServedThenPushesTheBowlAndStandsIdleAfterTheMeal()
    {
        Handle(PetEvent.FoodServed);
        Assert.Equal(PetState.Feeding, _pet.State);

        Handle(PetEvent.MealDone);
        Assert.Equal(PetState.Feeding, _pet.State);

        Handle(PetEvent.PushStarted);
        Assert.Equal(PetState.Pushing, _pet.State);

        Handle(PetEvent.MealDone);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void ADragEndsTheMeal()
    {
        Handle(PetEvent.FoodServed, PetEvent.DragStarted);

        Assert.Equal(PetState.Dragged, _pet.State);
    }

    [Fact]
    public void IgnoresTouchWhilePushingTheBowl()
    {
        Handle(PetEvent.FoodServed);
        Assert.False(_pet.IgnoresTouch);

        Handle(PetEvent.PushStarted, PetEvent.DragStarted, PetEvent.WanderDue);

        Assert.Equal(PetState.Pushing, _pet.State);
        Assert.True(_pet.IgnoresTouch);
    }

    [Fact]
    public void PushesOnlyWhileEating()
    {
        Handle(PetEvent.PushStarted);

        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Theory]
    [InlineData(PetEvent.WanderDue)]
    [InlineData(PetEvent.DragStarted)]
    [InlineData(PetEvent.DragStarted, PetEvent.Dropped)]
    public void IsServedOnlyWhileIdle(params PetEvent[] before)
    {
        Handle(before);
        PetState state = _pet.State;

        Handle(PetEvent.FoodServed);

        Assert.Equal(state, _pet.State);
    }

    [Fact]
    public void DoesNotWanderWhileEating()
    {
        Handle(PetEvent.FoodServed, PetEvent.WanderDue, PetEvent.Arrived);

        Assert.Equal(PetState.Feeding, _pet.State);
    }

    [Fact]
    public void IsPettedFromIdleAndStandsIdleWhenThePettingIsDone()
    {
        Handle(PetEvent.PettingStarted);
        Assert.Equal(PetState.BeingPetted, _pet.State);

        Handle(PetEvent.WanderDue, PetEvent.FoodServed, PetEvent.ChaseStarted);
        Assert.Equal(PetState.BeingPetted, _pet.State);

        Handle(PetEvent.PettingDone);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void ADragEndsThePetting()
    {
        Handle(PetEvent.PettingStarted, PetEvent.DragStarted);

        Assert.Equal(PetState.Dragged, _pet.State);
    }

    [Theory]
    [InlineData(PetEvent.WanderDue)]
    [InlineData(PetEvent.FoodServed)]
    [InlineData(PetEvent.ChaseStarted)]
    [InlineData(PetEvent.DragStarted)]
    public void IsPettedOnlyWhileIdle(PetEvent before)
    {
        Handle(before);
        PetState state = _pet.State;

        Handle(PetEvent.PettingStarted);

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

    [Fact]
    public void FetchesFromIdleAndStandsIdleWhenDone()
    {
        Handle(PetEvent.ChaseStarted);
        Assert.Equal(PetState.Fetching, _pet.State);

        Handle(PetEvent.FetchDone);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void CanBePickedUpWhileFetching()
    {
        Handle(PetEvent.ChaseStarted, PetEvent.DragStarted);

        Assert.Equal(PetState.Dragged, _pet.State);
    }

    [Fact]
    public void DoesNotFetchWhileWalking()
    {
        Handle(PetEvent.WanderDue, PetEvent.ChaseStarted);

        Assert.Equal(PetState.Walk, _pet.State);
    }

    [Fact]
    public void RestsThenSleepsThenStandsIdle()
    {
        Handle(PetEvent.RestStarted);
        Assert.Equal(PetState.Resting, _pet.State);

        Handle(PetEvent.FellAsleep);
        Assert.Equal(PetState.Sleeping, _pet.State);

        Handle(PetEvent.RestDone);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void FetchesABoneAndHasItUntilItIsTaken()
    {
        Handle(PetEvent.BoneTripStarted);
        Assert.Equal(PetState.FetchingBone, _pet.State);

        Handle(PetEvent.BoneFound);
        Assert.Equal(PetState.WithBone, _pet.State);

        Handle(PetEvent.WanderDue, PetEvent.FoodServed, PetEvent.PettingStarted, PetEvent.RestStarted, PetEvent.ChaseStarted);
        Assert.Equal(PetState.WithBone, _pet.State);

        Handle(PetEvent.BoneDone);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void FetchesHisBowlAndHasItUntilHePutsItAside()
    {
        Handle(PetEvent.BowlTripStarted);
        Assert.Equal(PetState.FetchingBowl, _pet.State);

        Handle(PetEvent.BowlFound);
        Assert.Equal(PetState.WithBowl, _pet.State);

        Handle(PetEvent.WanderDue, PetEvent.FoodServed, PetEvent.PettingStarted, PetEvent.RestStarted, PetEvent.BoneTripStarted);
        Assert.Equal(PetState.WithBowl, _pet.State);

        Handle(PetEvent.BowlDone);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void PlaysWithTheRopeAndTugsUntilItIsDone()
    {
        Handle(PetEvent.RopeFound);
        Handle(PetEvent.WanderDue, PetEvent.FoodServed, PetEvent.BoneTripStarted);
        Assert.Equal(PetState.WithRope, _pet.State);

        Handle(PetEvent.TugStarted);
        Assert.Equal(PetState.Tugging, _pet.State);

        Handle(PetEvent.TugDone);
        Assert.Equal(PetState.WithRope, _pet.State);

        Handle(PetEvent.RopeDone);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void FallsWhenHeLosesTheRopeInTheAir()
    {
        Handle(PetEvent.RopeFound, PetEvent.TugStarted, PetEvent.Dropped);

        Assert.Equal(PetState.Falling, _pet.State);
    }

    [Fact]
    public void PlaysWithTheDuckFromIdleAndStandsIdleWhenItIsDone()
    {
        Handle(PetEvent.DuckPlayStarted);
        Handle(PetEvent.WanderDue, PetEvent.FoodServed, PetEvent.BoneTripStarted);
        Assert.Equal(PetState.PlayingWithDuck, _pet.State);

        Handle(PetEvent.DuckPlayDone);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void DoesATrickFromIdleAndStandsIdleWhenItIsDone()
    {
        Handle(PetEvent.TrickStarted);
        Assert.Equal(PetState.DoingTrick, _pet.State);

        Handle(PetEvent.WanderDue, PetEvent.FoodServed, PetEvent.PettingStarted, PetEvent.RestStarted, PetEvent.ChaseStarted);
        Assert.Equal(PetState.DoingTrick, _pet.State);

        Handle(PetEvent.TrickDone);
        Assert.Equal(PetState.Idle, _pet.State);
    }

    [Fact]
    public void GetsUpWithoutHavingSlept()
    {
        Handle(PetEvent.RestStarted, PetEvent.RestDone);

        Assert.Equal(PetState.Idle, _pet.State);
    }
}
