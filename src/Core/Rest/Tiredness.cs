using Core.Animation;
using Core.Menu;
using Core.Pet;
using Core.Play;
using Core.Snacks;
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
    private readonly ClipPlayer _player;
    private readonly Snacking _snacking;
    private readonly SnackOffer _snackOffer;

    public Tiredness(Meters meters, PetStateMachine pet, ClipPlayer player, Wandering wandering, Resting resting, Fetch fetch, PetMenu menu, Snacking snacking, SnackOffer snackOffer)
    {
        _meters = meters;
        _pet = pet;
        _resting = resting;
        _fetch = fetch;
        _menu = menu;
        _player = player;
        _snacking = snacking;
        _snackOffer = snackOffer;

        ShowInFidgets();
        meters.Changed += ShowInFidgets;
        wandering.TooTiredToWalk += resting.LieDownForAWhile;
    }

    private bool IsStillFetching => _fetch.WantsBall && !_menu.IsOpen;

    private bool MayStillHaveASnack => _snackOffer.IsOpen || _snacking.IsAsked;

    public void Step()
    {
        if (_meters.IsCrashed && _pet.State == PetState.Idle && !IsStillFetching && !MayStillHaveASnack)
        {
            _resting.Crash();
        }
    }

    private void ShowInFidgets()
    {
        _player.IsSleepy = _meters.IsTired;
        _player.IsHappy = _meters.IsHappy;
    }
}
