using Core.Animation;
using Core.Pet;

namespace Core.Tricks;

public class Performing
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly KnownTricks _known;
    private Trick? _asked;
    private Trick? _doing;

    public Performing(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, KnownTricks known)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _known = known;

        _player.FrameStarted += FinishOnTheLastFrame;
        _pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                Forget();
            }
        };
    }

    public event Action<Trick>? Finished;

    public event Action? Changed;

    public bool IsBusy => _asked is not null || _doing is not null;

    public bool CanAsk => !IsBusy && _pet.State is not (PetState.Dragged or PetState.Falling);

    public void Request(Trick trick)
    {
        if (CanAsk && _known.Knows(trick))
        {
            _asked = trick;
            Changed?.Invoke();
        }
    }

    public void Step()
    {
        if (_asked is { } trick && _pet.State == PetState.Idle)
        {
            _asked = null;
            _doing = trick;
            _player.ReplaceNext([.. _player.LookBackFirst, TrickClips.Of(trick)], ClipNames.IdleLoop);
            _pet.Handle(PetEvent.TrickStarted);
        }
    }

    private void FinishOnTheLastFrame(string clip, int frame)
    {
        if (_doing is { } trick && clip == TrickClips.Of(trick) && _clips.IsLastFrame(clip, frame))
        {
            _doing = null;
            _pet.Handle(PetEvent.TrickDone);
            Finished?.Invoke(trick);
            Changed?.Invoke();
        }
    }

    private void Forget()
    {
        if (IsBusy)
        {
            _asked = null;
            _doing = null;
            Changed?.Invoke();
        }
    }
}
