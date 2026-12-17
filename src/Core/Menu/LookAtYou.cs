using Core.Animation;
using Core.Pet;

namespace Core.Menu;

public class LookAtYou
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private bool _looking;

    public LookAtYou(PetMenu menu, PetStateMachine pet, ClipPlayer player)
    {
        _pet = pet;
        _player = player;

        menu.Opened += TurnToYou;
        menu.Closed += TurnBack;
        pet.Entered += state =>
        {
            if (state != PetState.Idle)
            {
                _looking = false;
            }
            else if (menu.IsOpen)
            {
                TurnToYou();
            }
        };
    }

    private void TurnToYou()
    {
        if (_pet.State != PetState.Idle || _looking)
        {
            return;
        }

        _looking = true;
        if (_player.CurrentClip is ClipNames.IdleLoop or ClipNames.IdleBlink)
        {
            // look_turn starts on the idle rest pose, so he can turn at once
            _player.Play(ClipNames.LookTurn, ClipNames.LookLoop);
        }
        else
        {
            // a fidget or the end of a walk: turn when it ends
            _player.ReplaceNext([ClipNames.LookTurn], ClipNames.LookLoop);
        }
    }

    private void TurnBack()
    {
        if (!_looking)
        {
            return;
        }

        _looking = false;
        if (_pet.State != PetState.Idle)
        {
            return;
        }

        if (_player.CurrentClip is ClipNames.LookLoop or ClipNames.LookBlink)
        {
            // look_back starts on the head pose of the watching loop, so he can turn back at once
            _player.Play(ClipNames.LookBack, ClipNames.IdleLoop);
        }
        else if (_player.CurrentClip == ClipNames.LookTurn)
        {
            _player.ReplaceNext([ClipNames.LookBack], ClipNames.IdleLoop);
        }
        else
        {
            // closed before he started turning: he never turns
            _player.ReplaceNext([], ClipNames.IdleLoop);
        }
    }
}
