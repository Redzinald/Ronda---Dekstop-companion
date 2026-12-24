using Core.Animation;
using Core.Pet;
using Core.Play;
using Core.Settings;

namespace Core.Petting;

public class Stroking
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Fetch _fetch;
    private readonly Ball _ball;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private PetKind? _kind;
    private int _loopsLeft;
    private bool _ending;
    private DateTimeOffset _keepUntil;

    public Stroking(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Fetch fetch, Ball ball, TimeProvider time, RondaSettings settings, Random random)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _fetch = fetch;
        _ball = ball;
        _time = time;
        _settings = settings;
        _random = random;

        _player.FrameStarted += NextLoopOrEnd;
        _pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                Forget();
            }
        };
    }

    public event Action? Finished;

    public bool IsAsked { get; private set; }

    public bool RubbingKeepsItUp => _kind == PetKind.Cursor && !_ending;

    private bool CanStayPut => !(_fetch.WantsBall || _ball.IsMoving || _ball.IsHeld);

    public void Request()
    {
        if (_pet.State is PetState.Dragged or PetState.Falling)
        {
            return;
        }

        if (_kind is not null && !_ending)
        {
            _loopsLeft = Math.Max(_loopsLeft, _settings.PetLoops);
            return;
        }

        IsAsked = true;
    }

    public void Step()
    {
        if (IsAsked && _pet.State == PetState.Idle)
        {
            IsAsked = false;
            Start(PickKind(), _settings.PetLoops, TimeSpan.Zero);
        }
    }

    public void PetByCursor()
    {
        if (_pet.State == PetState.Idle && !IsAsked)
        {
            Start(PetKind.Cursor, _settings.CursorPetLoops, _settings.CursorPetFirstFor);
        }
    }

    public void KeepUp()
    {
        DateTimeOffset until = _time.GetUtcNow() + _settings.RubKeepsPettingFor;
        if (RubbingKeepsItUp && until > _keepUntil)
        {
            _keepUntil = until;
        }
    }

    private void Start(PetKind kind, int loops, TimeSpan keepFor)
    {
        PetClips clips = PetClips.Of(kind);
        List<string> petting = [];
        if (_player.CurrentClip is ClipNames.LookTurn or ClipNames.LookLoop or ClipNames.LookBlink)
        {
            petting.Add(ClipNames.LookBack);
        }

        petting.AddRange([clips.Start, clips.Loop, clips.End]);
        _player.ReplaceNext(petting, ClipNames.IdleLoop);
        _kind = kind;
        _loopsLeft = loops;
        _ending = false;
        _keepUntil = _time.GetUtcNow() + keepFor;
        _pet.Handle(PetEvent.PettingStarted);
    }

    private PetKind PickKind()
    {
        List<KeyValuePair<PetKind, int>> kinds = [.. _settings.PetKindWeights.Where(each => each.Value > 0 && (each.Key != PetKind.Belly || CanStayPut))];
        int roll = _random.Next(kinds.Sum(each => each.Value));
        foreach ((PetKind kind, int weight) in kinds)
        {
            if (roll < weight)
            {
                return kind;
            }

            roll -= weight;
        }

        return PetKind.Strokes;
    }

    private void NextLoopOrEnd(string clip, int frame)
    {
        if (_kind is not { } kind || frame != _clips.FramesOf(clip) - 1)
        {
            return;
        }

        PetClips clips = PetClips.Of(kind);
        if (clip == clips.Loop && !_ending)
        {
            _loopsLeft = Math.Max(0, _loopsLeft - 1);
            if (_loopsLeft > 0 || _time.GetUtcNow() < _keepUntil)
            {
                _player.ReplaceNext([clips.Loop, clips.End], ClipNames.IdleLoop);
            }
            else
            {
                _ending = true;
            }
        }
        else if (clip == clips.End)
        {
            _kind = null;
            _pet.Handle(PetEvent.PettingDone);
            Finished?.Invoke();
        }
    }

    private void Forget()
    {
        IsAsked = false;
        _kind = null;
        _ending = false;
    }
}
