using Core.Animation;
using Core.Ground;
using Core.Hiding;
using Core.Interfaces;
using Core.Menu;
using Core.Pet;
using Core.Play;
using Core.Settings;
using Core.Stats;

namespace Core.WindowGrab;

public class WindowTrip
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly PetMenu _menu;
    private readonly FullscreenHiding _hiding;
    private readonly Fetch _fetch;
    private readonly Meters _meters;
    private readonly IIdleMonitor _idle;
    private readonly IAppWindows _windows;
    private readonly WindowGrabPlanner _planner;
    private readonly WindowInTeeth _teeth;
    private readonly WindowGrabClock _clock;
    private readonly CurrentUserSettings _user;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private readonly Stride _stride;

    private bool _isSent;
    private bool _isLeaving;
    private Facing _biteFacing;
    private double _walkStretch;
    private int _floorY;
    private double _risen;
    private double _riseWhenFrameEnds;
    private Coordinates _dog = new(0, 0);

    public WindowTrip(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, PetMenu menu, FullscreenHiding hiding, Fetch fetch, Meters meters, IIdleMonitor idle, IAppWindows windows, WindowGrabPlanner planner, WindowInTeeth teeth, WindowGrabClock clock, CurrentUserSettings user, RondaSettings settings, Random random)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _turning = turning;
        _menu = menu;
        _hiding = hiding;
        _fetch = fetch;
        _meters = meters;
        _idle = idle;
        _windows = windows;
        _planner = planner;
        _teeth = teeth;
        _clock = clock;
        _user = user;
        _settings = settings;
        _random = random;
        _stride = new Stride(clips);

        _menu.Opened += LetGo;
    }

    private bool IsDue => _isSent || (_clock.IsDue && IsFullOfEnergy && _idle.IdleFor < _settings.BoredAfter);

    private bool IsFullOfEnergy => _meters.Energy >= _settings.WindowGrabEnergyFrom;

    private bool IsFree => !_menu.IsOpen
        && !_hiding.IsHidden
        && !_fetch.WantsBall
        && IsUpForIt
        && _player.IsIdling;

    private bool IsUpForIt => _user.Value.GrabsWindows && _meters.WantsToPlay && !_meters.IsSad;

    private bool HasToLetGo => !_user.Value.GrabsWindows || _hiding.IsHidden || _teeth.IsTaken;

    private bool IsOver => _player.IsIdling
        || (_player.CurrentClip is ClipNames.WindowLetGo or ClipNames.StopWalk or ClipNames.WindowSpot && _clips.IsLastFrame(_player.CurrentClip, _player.CurrentFrame));

    public void SendNow()
    {
        if (_pet.State != PetState.GrabbingWindow && IsUpForIt)
        {
            _isSent = true;
            _menu.Close();
        }
    }

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        _dog = position;
        if (_pet.State == PetState.Idle && IsFree && IsDue)
        {
            SetOff(workArea, window);
        }

        if (_pet.State == PetState.GrabbingWindow)
        {
            GoOn(window);
        }

        return _dog;
    }

    private void SetOff(SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        _isSent = false;
        if (_planner.Plan(_dog, workArea, window, _windows.FrontToBack) is not { } plan)
        {
            _clock.LookAgainLater();
            return;
        }

        _clock.Restart();
        _teeth.Aim(plan.Window, plan.Bite, workArea);
        _isLeaving = false;
        _biteFacing = plan.Bite.Facing;
        _walkStretch = plan.WalkStretch;
        _floorY = _dog.Y;
        _risen = 0;
        _riseWhenFrameEnds = 0;
        if (plan.WalkClips.Count > 0)
        {
            _turning.Face(plan.WalkFacing);
            _stride.Begin(_dog.X, plan.WalkFacing);
        }

        IReadOnlyList<string> all = [.. plan.WalkClips, ClipNames.WindowSpot, plan.BiteClip, .. WithTheWindow(plan)];
        _player.Play(all[0], ClipNames.IdleLoop);
        _player.PlayNext(all.Skip(1));
        _pet.Handle(PetEvent.WindowGrabStarted);
    }

    private IEnumerable<string> WithTheWindow(WindowGrabPlan plan)
    {
        IEnumerable<string> moving = plan.Bite.WalksOff
            ? [ClipNames.WindowHeave, ClipNames.WindowWalkStart, .. Enumerable.Repeat(ClipNames.WindowWalkLoop, plan.Loops), ClipNames.WindowWalkStop]
            : [ClipNames.WindowBackStart, .. Enumerable.Repeat(ClipNames.WindowBackLoop, plan.Loops), ClipNames.WindowBackStop];
        IEnumerable<string> shaking = _random.NextDouble() < _settings.WindowShakeChance ? [ClipNames.WindowShake] : [];
        return [.. moving, ClipNames.WindowHoldLoop, .. shaking, ClipNames.WindowLetGo];
    }

    private void GoOn(DogWindowDimensions window)
    {
        _isLeaving |= _player.CurrentClip == ClipNames.WindowLetGo;
        if (!_isLeaving && HasToLetGo)
        {
            LetGo();
        }

        if (_player.CurrentClip == ClipNames.WindowSpot && _player.CurrentFrame == 0)
        {
            _turning.Face(_biteFacing);
            _stride.Begin(_dog.X, _biteFacing);
        }

        MoveAlong(window);
        if (!_isLeaving && !_teeth.TryFollow(_player.CurrentClip, _player.CurrentFrame, _dog, window))
        {
            LetGo();
        }

        if (_isLeaving && IsOver)
        {
            _pet.Handle(PetEvent.WindowGrabDone);
        }
    }

    private void MoveAlong(DogWindowDimensions window)
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        bool isWalkingThere = clip is ClipNames.StartWalk or ClipNames.WalkLoop or ClipNames.StopWalk;
        _stride.Step(clip, frame, isWalkingThere ? _walkStretch : 1);
        _risen = clip == ClipNames.WindowLetGo ? _risen * _settings.WindowGapKeptPerFrame : _risen + _riseWhenFrameEnds;
        _riseWhenFrameEnds = _clips.RiseOf(clip, frame);
        _dog = new Coordinates(_stride.XAfter(_stride.Moved, window), _floorY - window.ToScreen(_risen));
    }

    private void LetGo()
    {
        if (_pet.State != PetState.GrabbingWindow || _isLeaving)
        {
            return;
        }

        _isLeaving = true;
        switch (_player.CurrentClip)
        {
            case ClipNames.WalkLoop:
                _player.ReplaceNext([ClipNames.StopWalk]);
                _player.EndAfterAnyOf(_settings.StopWalkCanFollowFrames);
                break;
            case ClipNames.StartWalk:
                _player.ReplaceNext([ClipNames.StopWalk]);
                break;
            case ClipNames.StopWalk or ClipNames.WindowSpot or ClipNames.WindowLetGo:
                _player.ReplaceNext([]);
                break;
            default:
                _stride.Begin(_dog.X, _biteFacing);
                _player.Play(ClipNames.WindowLetGo, ClipNames.IdleLoop);
                break;
        }
    }
}
