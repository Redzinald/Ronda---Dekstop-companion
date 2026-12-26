using Core.Animation;
using Core.Hiding;
using Core.Pet;
using Core.Settings;
using Core.Tricks;

namespace Core.Snacks;

public class Snacking
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly SnackAim _aim;
    private readonly Biscuit _biscuit;
    private readonly SnackStock _stock;
    private readonly FullscreenHiding _hiding;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private Trick? _forTrick;
    private int _strip = SnackClips.Level;
    private int _ticksUntilHeadTurns;
    private bool _isTurning;
    private bool _isPuttingBack;
    private long? _behindHimSince;
    private Coordinates _dog = new(0, 0);
    private DogWindowDimensions _window = new(0, 0);

    public Snacking(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, SnackAim aim, Biscuit biscuit, SnackStock stock, FullscreenHiding hiding, TimeProvider time, RondaSettings settings)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _turning = turning;
        _aim = aim;
        _biscuit = biscuit;
        _stock = stock;
        _hiding = hiding;
        _time = time;
        _settings = settings;

        biscuit.Clicked += PutBack;
        player.Ticked += WatchTheBiscuit;
        player.FrameStarted += Continue;
        pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                Forget();
            }
        };
    }

    public event Action? Asked;

    public event Action<Trick?>? Eaten;

    public bool IsAsked { get; private set; }

    public bool IsFullscreenOn => _hiding.IsHidden || _hiding.Covers(_biscuit.Follow());

    private bool IsWatching => _pet.State == PetState.Snacking && _player.CurrentClip == SnackClips.Look(_strip);

    public void Request()
    {
        if (!_stock.IsEmpty && _pet.State is not (PetState.Dragged or PetState.Falling or PetState.Snacking))
        {
            IsAsked = true;
            Asked?.Invoke();
        }
    }

    public void MakeItTheTreatFor(Trick trick)
    {
        if (IsAsked)
        {
            _forTrick = trick;
        }
    }

    public void Step(Coordinates dog, DogWindowDimensions window)
    {
        _dog = dog;
        _window = window;
        if (IsAsked && _pet.State == PetState.Idle)
        {
            Start();
        }
        else if (_pet.State == PetState.Snacking && _player.CurrentClip == ClipNames.SnackSit && _player.CurrentFrame == 0)
        {
            TurnToTheBiscuit();
        }
    }

    private void Start()
    {
        if (IsFullscreenOn)
        {
            Forget();
            return;
        }

        IsAsked = false;
        _strip = SnackClips.Level;
        _player.ReplaceNext([.. _player.LookBackFirst, ClipNames.SnackSit], SnackClips.Look(SnackClips.Level));
        _pet.Handle(PetEvent.SnackStarted);
    }

    private void TurnToTheBiscuit()
    {
        _turning.Face(_biscuit.Follow().X < _window.CenterOf(_dog).X ? Facing.Left : Facing.Right);
        _biscuit.TakeOut();
    }

    private void WatchTheBiscuit()
    {
        if (_biscuit.IsInYourHand && (_biscuit.OutFor >= _settings.SnackWaitFor || IsFullscreenOn))
        {
            PutBack();
        }

        if (!IsWatching)
        {
            return;
        }

        if (_isPuttingBack)
        {
            GetUpOnceHisHeadIsLevel();
            return;
        }

        SpritePoint biscuit = InHisFrame(_biscuit.Follow());
        int wanted = _aim.StripFor(biscuit);
        TurnHeadToward(wanted);
        if (Math.Abs(_strip - wanted) <= 1 && _aim.DistanceToMouth(_strip, biscuit) <= _settings.SnackReach)
        {
            Take();
        }
        else if (HasBeenBehindHim(biscuit))
        {
            TurnRound();
        }
    }

    private void TurnHeadToward(int strip)
    {
        _ticksUntilHeadTurns = Math.Max(0, _ticksUntilHeadTurns - 1);
        if (strip != _strip && _ticksUntilHeadTurns == 0)
        {
            _ticksUntilHeadTurns = (int)Math.Round(_settings.PaceFrame / _settings.TickInterval);
            _strip += Math.Sign(strip - _strip);
            _player.SwapLoop(SnackClips.Look(_strip));
        }
    }

    private void Take()
    {
        string clip = SnackClips.Take(_strip);
        SpritePoint mouth = _aim.TakePoint(_strip);
        Coordinates inHisFrame = new(_window.ToScreen(_turning.Facing.InFrame(mouth.X)), _window.ToScreen(mouth.Y));
        _biscuit.SlideTo(_dog + inHisFrame, _clips.FrameDurationOf(clip) * _clips.TakenFrameOf(clip)!.Value);
        _player.Play(clip, ClipNames.IdleLoop);
        _player.PlayNext([ClipNames.SnackCrunch, ClipNames.SnackCrumbs]);
    }

    private bool HasBeenBehindHim(SpritePoint biscuit)
    {
        if (biscuit.X <= _settings.SnackTurnPast)
        {
            _behindHimSince = null;
            return false;
        }

        _behindHimSince ??= _time.GetTimestamp();
        return _time.GetElapsedTime(_behindHimSince.Value) >= _settings.SnackTurnAfter;
    }

    private void TurnRound()
    {
        _behindHimSince = null;
        _isTurning = true;
        _strip = SnackClips.Level;
        _player.Play(ClipNames.SnackTurn, SnackClips.Look(SnackClips.Level));
    }

    private void PutBack()
    {
        _isPuttingBack = true;
        _biscuit.PutAway();
        if (!IsWatching)
        {
            _player.ReplaceNext([ClipNames.SnackUp], ClipNames.IdleLoop);
        }
    }

    private void GetUpOnceHisHeadIsLevel()
    {
        if (_strip == SnackClips.Level)
        {
            _player.Play(ClipNames.SnackUp, ClipNames.IdleLoop);
        }
        else
        {
            TurnHeadToward(SnackClips.Level);
        }
    }

    private void Continue(string clip, int frame)
    {
        if (_pet.State != PetState.Snacking)
        {
            return;
        }

        if (_isTurning && (clip == ClipNames.SnackUp || clip == SnackClips.Look(SnackClips.Level)))
        {
            _isTurning = false;
            _turning.Face(_turning.Facing == Facing.Left ? Facing.Right : Facing.Left);
        }
        else if (_biscuit.IsOut && clip == SnackClips.Take(_strip) && frame == _clips.TakenFrameOf(clip))
        {
            _biscuit.PutAway();
            _stock.TakeOne();
            Eaten?.Invoke(_forTrick);
        }
        else if (clip is ClipNames.SnackCrumbs or ClipNames.SnackUp && _clips.IsLastFrame(clip, frame))
        {
            Forget();
            _pet.Handle(PetEvent.SnackDone);
        }
    }

    private SpritePoint InHisFrame(Coordinates biscuit)
    {
        (int x, int y) = biscuit - _dog;
        return new SpritePoint(_turning.Facing.InFrame(x / _window.Scale), y / _window.Scale);
    }

    private void Forget()
    {
        IsAsked = false;
        _forTrick = null;
        _isTurning = false;
        _isPuttingBack = false;
        _behindHimSince = null;
        _biscuit.PutAway();
    }
}
