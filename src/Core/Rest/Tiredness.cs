using Core.Animation;
using Core.Menu;
using Core.Pet;
using Core.Play;
using Core.Stats;
using Core.Wander;

namespace Core.Rest;

public class Tiredness
{
    private readonly Meters _meters;
    private readonly PetStateMachine _pet;
    private readonly Resting _resting;
    private readonly Fetch _fetch;
    private readonly PetMenu _menu;

    public Tiredness(Meters meters, PetStateMachine pet, ClipPlayer player, Wandering wandering, Resting resting, Fetch fetch, PetMenu menu)
    {
        _meters = meters;
        _pet = pet;
        _resting = resting;
        _fetch = fetch;
        _menu = menu;

        player.IsSleepy = meters.IsTired;
        meters.Changed += () => player.IsSleepy = meters.IsTired;
        wandering.TooTiredToWalk += resting.LieDownForAWhile;
    }

    private bool IsStillFetching => _fetch.WantsBall && !_menu.IsOpen;

    public void Step()
    {
        if (_meters.IsCrashed && _pet.State == PetState.Idle && !IsStillFetching)
        {
            _resting.Crash();
        }
    }
}
