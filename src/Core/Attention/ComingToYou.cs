using Core.Animation;
using Core.Ground;
using Core.Hiding;
using Core.Interfaces;
using Core.Menu;
using Core.Pet;
using Core.Play;
using Core.Settings;
using Core.Stats;
using Core.Wander;

namespace Core.Attention;

public class ComingToYou(PetStateMachine pet, ClipPlayer player, WalkToSpot walks, Wandering wandering, LookAtYou look, PetMenu menu, FullscreenHiding hiding, Fetch fetch, Ball ball, Meters meters, IIdleMonitor idle, IMouseCursor cursor, CurrentUserSettings user, RondaSettings settings)
{
    private bool _isFollowing;
    private bool _isLooking;
    private bool _hasWalkedThisLowMood;

    public bool HasReachedYou => _isFollowing && _isLooking;

    public bool StepsAreHeard { get; private set; }

    private bool WantsYou => meters.IsSad && !meters.IsTired && idle.IdleFor < settings.PcInUseWithin;

    private bool SomethingElseIsOn => menu.IsOpen || hiding.IsHidden || fetch.WantsBall || ball.IsHeld || !user.Value.WalksAround;

    public void Step(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        _hasWalkedThisLowMood &= meters.IsSad;
        StepsAreHeard &= pet.State == PetState.Walk;
        bool follows = WantsYou && !SomethingElseIsOn;
        if (!_isFollowing && follows && pet.State == PetState.Idle)
        {
            _isFollowing = true;
            _isLooking = false;
        }

        if (!_isFollowing)
        {
            return;
        }

        if (!follows || pet.State is not (PetState.Idle or PetState.Walk))
        {
            GoOn();
        }
        else if (pet.State == PetState.Walk)
        {
            AdjustTheWalk(position, workArea, window);
        }
        else
        {
            WalkAfterTheCursorOrLook(position, workArea, window);
        }
    }

    private void WalkAfterTheCursorOrLook(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        double furtherThan = _isLooking ? settings.FollowsCursorPast : settings.UnderCursorWithin;
        if (cursor.GetPosition() is { } at && walks.PlanTo(at.X, furtherThan, position, workArea, window) is { } plan)
        {
            _isLooking = false;
            look.TurnBack();
            wandering.WalkAlong(plan, position, workArea);
            StepsAreHeard = !_hasWalkedThisLowMood;
            _hasWalkedThisLowMood = true;
            return;
        }

        _isLooking = true;
        wandering.RestartWait();
        look.TurnToYou();
    }

    private void AdjustTheWalk(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        if (player.CurrentClip == ClipNames.WalkLoop && player.CurrentFrame == 0 && cursor.GetPosition() is { } at)
        {
            player.ReplaceNext(walks.RestOfTheWalkTo(at.X, position, workArea, window));
        }
    }

    private void GoOn()
    {
        _isFollowing = false;
        if (!menu.IsOpen)
        {
            look.TurnBack();
        }
    }
}
