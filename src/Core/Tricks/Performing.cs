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
    private bool _wantsToBark;
    private bool _isBarking;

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

    public event Action<Trick>? Failed;

    public event Action? Changed;

    public Lesson? Lesson { get; private set; }

    public Trick? Doing => _doing;

    public Trick? Current => _doing ?? _asked;

    public bool IsFailing => Lesson is { IsLearned: false };

    public bool IsBusy => Current is not null || Lesson is not null;

    public bool CanAsk => !IsBusy && !_pet.IsOffTheGround;

    public void Request(Trick trick)
    {
        if (CanAsk && _known.Knows(trick))
        {
            _asked = trick;
            Changed?.Invoke();
        }
    }

    public void Try(Lesson lesson)
    {
        if (CanAsk)
        {
            _asked = lesson.Trick;
            Lesson = lesson;
            Changed?.Invoke();
        }
    }

    public string LastClipOf(Trick trick)
    {
        return IsFailing ? TrickClips.FailOf(trick) : TrickClips.LastOf(trick);
    }

    public void BarkHappily()
    {
        _wantsToBark = !_pet.IsOffTheGround && _pet.State is not (PetState.Resting or PetState.Sleeping);
    }

    public void CallOff()
    {
        if (_doing is not null)
        {
            _doing = null;
            Lesson = null;
            _player.ReplaceNext(_player.LookBackFirst, ClipNames.IdleLoop);
            _pet.Handle(PetEvent.TrickDone);
            Changed?.Invoke();
        }
    }

    public void StopAtOnce()
    {
        bool hadStarted = IsBusy && _asked is null;
        Forget();
        _wantsToBark = false;
        if (hadStarted)
        {
            _player.Play(ClipNames.IdleLoop, ClipNames.IdleLoop);
            _pet.Handle(PetEvent.TrickDone);
        }
    }

    public void Step()
    {
        if (_pet.State != PetState.Idle)
        {
            return;
        }

        if (_wantsToBark)
        {
            _wantsToBark = false;
            _isBarking = true;
            Start(ClipNames.HappyBarkOnce, ClipNames.IdleLoop);
        }
        else if (_asked is { } trick)
        {
            _asked = null;
            _doing = trick;
            if (IsFailing)
            {
                Start(TrickClips.FailOf(trick), ClipNames.IdleLoop);
            }
            else
            {
                Start(TrickClips.FirstOf(trick), TrickClips.LoopAfter(trick));
            }
        }
    }

    private void Start(string clip, string thenLoop)
    {
        _player.ReplaceNext([.. _player.LookBackFirst, clip], thenLoop);
        _pet.Handle(PetEvent.TrickStarted);
    }

    private void FinishOnTheLastFrame(string clip, int frame)
    {
        if (_doing is { } trick && clip == LastClipOf(trick) && _clips.IsLastFrame(clip, frame))
        {
            _doing = null;
            if (Lesson is null)
            {
                Finish(trick, Finished);
            }
        }
        else if (Lesson is { } lesson && clip == TrickClips.AsTheSignDrops(lesson.IsLearned) && _clips.IsLastFrame(clip, frame))
        {
            Lesson = null;
            Finish(lesson.Trick, lesson.IsLearned ? Finished : Failed);
        }
        else if (_isBarking && clip == ClipNames.HappyBarkOnce && _clips.IsLastFrame(clip, frame))
        {
            _isBarking = false;
            _pet.Handle(PetEvent.TrickDone);
        }
    }

    private void Finish(Trick trick, Action<Trick>? tell)
    {
        _pet.Handle(PetEvent.TrickDone);
        tell?.Invoke(trick);
        Changed?.Invoke();
    }

    private void Forget()
    {
        _wantsToBark = false;
        _isBarking = false;
        if (IsBusy)
        {
            _asked = null;
            _doing = null;
            Lesson = null;
            Changed?.Invoke();
        }
    }
}
