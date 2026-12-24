using Core.Animation;
using Core.BoneCollect;
using Core.Chance;
using Core.DragAndDrop;
using Core.Ground;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Play;
using Core.Presents;
using Core.Settings;
using Core.Stats;

namespace Core.BoneFetch;

public class BoneTrip
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly BoneSpot _spot;
    private readonly PetMenu _menu;
    private readonly FullscreenHiding _hiding;
    private readonly Fetch _fetch;
    private readonly BoneCollecting _collecting;
    private readonly PresentSchedule _presents;
    private readonly PresentOpening _opening;
    private readonly Meters _meters;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private readonly Stride _stride;

    private long _waitingSince;
    private int _taken;
    private bool _isSent;
    private bool _isSentForPresent;
    private bool _tripIsOn;
    private long? _goneSince;
    private TimeSpan _goneFor;
    private bool _hasBone;
    private bool _takeOnceHeStops;
    private Coordinates _dog = new(0, 0);
    private SpaceWithoutTaskbar _home = new(0, 0, 0, 0);
    private DogWindowDimensions _window = new(0, 0);

    public BoneTrip(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, BoneSpot spot, GrabAndDrop grabAndDrop, PetMenu menu, FullscreenHiding hiding, Fetch fetch, BoneCollecting collecting, PresentSchedule presents, PresentOpening opening, Meters meters, TimeProvider time, RondaSettings settings, Random random)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _turning = turning;
        _spot = spot;
        _menu = menu;
        _hiding = hiding;
        _fetch = fetch;
        _collecting = collecting;
        _presents = presents;
        _opening = opening;
        _meters = meters;
        _time = time;
        _settings = settings;
        _random = random;
        _stride = new Stride(clips);

        grabAndDrop.BoneClicked += TakeOrWaitTillHeStops;
        _pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                BreakOff();
            }
        };
        WaitForNextTrip();
    }

    public event Action? SetOut;

    public event Action? Taken;

    private TimeSpan Wait
    {
        get
        {
            TimeSpan grown = _settings.BoneEveryMin + (_settings.BoneEveryGrowsBy * _taken);
            TimeSpan wait = grown < _settings.BoneEveryMax ? grown : _settings.BoneEveryMax;
            return wait * (1 - (_settings.BoneWaitCutAtFullBond * _meters.Bond / Meters.Full));
        }
    }

    private bool IsDue => _isSent || _time.GetElapsedTime(_waitingSince) >= Wait;

    private bool IsFree => !_menu.IsOpen
        && !_hiding.IsHidden
        && !_fetch.WantsBall
        && IsUpForATrip
        && _player.IsIdling;

    private bool IsUpForATrip => !_meters.IsTired && !_meters.IsSad;

    private CarryClips Carrying => _spot.HoldsPresent ? CarryClips.Present : CarryClips.Bone;

    private bool IsTrotting => _player.CurrentClip == Carrying.TrotLoop || _player.CurrentClip == Carrying.TrotStop;

    public void SendNow(bool forPresent = false)
    {
        if (_tripIsOn || _hasBone || !IsUpForATrip)
        {
            return;
        }

        _isSent = true;
        _isSentForPresent = forPresent;
        _menu.Close();
    }

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea, DogWindowDimensions window)
    {
        _dog = position;
        _window = window;
        if (!_tripIsOn)
        {
            _home = workArea;
        }

        if (_pet.State == PetState.Idle && _hasBone)
        {
            HaveItAgain();
        }
        else if (_pet.State == PetState.Idle && IsDue && IsFree)
        {
            SetOff(everyWorkArea);
        }

        if (_pet.State == PetState.FetchingBone)
        {
            RunOffAndComeBack();
        }

        if (_pet.State == PetState.WithBone)
        {
            TrotInAndPlay();
        }

        return _dog;
    }

    private void SetOff(IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea)
    {
        if (NearestFreeEdge(everyWorkArea) is not { } edge)
        {
            WaitForNextTrip();
            return;
        }

        _tripIsOn = true;
        _goneSince = null;
        _turning.Face(edge);
        _stride.Begin(_dog.X, edge);
        _player.Play(ClipNames.BoneIdea, ClipNames.RunLoop);
        _player.PlayNext([ClipNames.StartRun]);
        _pet.Handle(PetEvent.BoneTripStarted);
        SetOut?.Invoke();
    }

    private Facing? NearestFreeEdge(IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea)
    {
        int leftRoom = _home.RoomToward(Facing.Left, _dog.X, _window);
        int rightRoom = _home.RoomToward(Facing.Right, _dog.X, _window);
        Facing[] nearestFirst = leftRoom <= rightRoom ? [Facing.Left, Facing.Right] : [Facing.Right, Facing.Left];
        foreach (Facing side in nearestFirst)
        {
            if (MonitorBeyond.Edge(_home, side, everyWorkArea) is null)
            {
                return side;
            }
        }

        return null;
    }

    private void RunOffAndComeBack()
    {
        if (_goneSince is { } since)
        {
            if (_time.GetElapsedTime(since) >= _goneFor)
            {
                ComeBack();
            }

            return;
        }

        MoveAlong();
        int outside = _stride.Direction == Facing.Left ? _home.X - _window.Width : _home.Right;
        bool isGone = _stride.Direction == Facing.Left ? _dog.X <= outside : _dog.X >= outside;
        if (isGone)
        {
            _dog = _dog with { X = outside };
            _goneSince = _time.GetTimestamp();
            _goneFor = _random.Between(_settings.BoneGoneMin, _settings.BoneGoneMax);
            _player.Play(ClipNames.BoneHoldLoop, ClipNames.BoneHoldLoop);
        }
    }

    private void ComeBack()
    {
        Facing inward = _stride.Direction == Facing.Left ? Facing.Right : Facing.Left;
        _spot.HoldsPresent = _isSentForPresent || _presents.IsDue;
        double room = (_home.Width / _window.Scale) - _clips.DistanceOf(Carrying.TrotStop);
        int loopsThatFit = (int)(room / _clips.DistanceOf(Carrying.TrotLoop));
        int loops = Math.Clamp(_random.Next(_settings.BoneTrotLoopsMin, _settings.BoneTrotLoopsMax + 1), 1, Math.Max(1, loopsThatFit));

        _tripIsOn = false;
        _hasBone = true;
        _turning.Face(inward);
        _stride.Begin(_dog.X, inward);
        _player.Play(Carrying.TrotLoop, Carrying.HoldLoop);
        _player.PlayNext([.. Enumerable.Repeat(Carrying.TrotLoop, loops - 1), Carrying.TrotStop]);
        _pet.Handle(PetEvent.BoneFound);
    }

    private void TrotInAndPlay()
    {
        if (IsTrotting)
        {
            MoveAlong();
            return;
        }

        if (_takeOnceHeStops)
        {
            Take();
            return;
        }

        string clip = _player.CurrentClip;
        if (!_clips.IsLastFrame(clip, _player.CurrentFrame))
        {
            return;
        }

        if (_spot.HoldsPresent)
        {
            OfferPresent(clip);
        }
        else if (clip == ClipNames.BoneHoldLoop)
        {
            _player.ReplaceNext(PickPlay(), ClipNames.BoneHoldLoop);
        }
        else if (clip is ClipNames.BoneTaken or ClipNames.BoneTakenLying or ClipNames.BallGive)
        {
            _pet.Handle(PetEvent.BoneDone);
        }
    }

    private void OfferPresent(string clip)
    {
        if (clip is ClipNames.BallHoldLoop or ClipNames.OfferWaitLoop)
        {
            int loops = _random.Next(_settings.PresentOfferLoopsMin, _settings.PresentOfferLoopsMax + 1);
            IEnumerable<string> stamping = Enumerable.Repeat(ClipNames.OfferLoop, loops);
            _player.ReplaceNext(clip == ClipNames.BallHoldLoop ? [ClipNames.OfferStart, .. stamping] : [.. stamping], ClipNames.OfferWaitLoop);
        }
    }

    private void MoveAlong()
    {
        _stride.Step(_player.CurrentClip, _player.CurrentFrame);
        _dog = _dog with { X = _stride.XAfter(_stride.Moved, _window) };
    }

    private IReadOnlyList<string> PickPlay()
    {
        if (_random.NextDouble() < _settings.BoneTossChance)
        {
            return [ClipNames.BoneToss];
        }

        int loops = _random.Next(_settings.BoneLyingLoopsMin, _settings.BoneLyingLoopsMax + 1);
        IEnumerable<string> lying = Enumerable.Range(0, loops)
            .Select(_ => _random.NextDouble() < _settings.BoneChewChance ? ClipNames.BoneChewLoop : ClipNames.BonePlayLoop);
        return [ClipNames.BoneLieDown, .. lying, ClipNames.BoneGetUp];
    }

    private void HaveItAgain()
    {
        _player.ReplaceNext([], Carrying.HoldLoop);
        _pet.Handle(PetEvent.BoneFound);
    }

    private void TakeOrWaitTillHeStops()
    {
        if (!_hasBone)
        {
            return;
        }

        if (IsTrotting)
        {
            _takeOnceHeStops = true;
        }
        else
        {
            Take();
        }
    }

    private void Take()
    {
        Coordinates bone = _spot.BoneAt(_dog, _window) ?? _window.CenterOf(_dog);
        bool isPresent = _spot.HoldsPresent;
        bool isLying = _player.CurrentClip is ClipNames.BoneLieDown or ClipNames.BoneChewLoop or ClipNames.BonePlayLoop;
        _hasBone = false;
        _spot.HoldsPresent = false;
        _takeOnceHeStops = false;
        WaitForNextTrip();
        if (isPresent)
        {
            _player.Play(ClipNames.BallGive, ClipNames.IdleLoop);
            _opening.Open(bone, _home, _window.Scale);
        }
        else
        {
            _taken++;
            _player.Play(isLying ? ClipNames.BoneTakenLying : ClipNames.BoneTaken, ClipNames.IdleLoop);
            _collecting.Collect(bone, _home, _window.Scale);
        }

        Taken?.Invoke();
    }

    private void BreakOff()
    {
        _takeOnceHeStops = false;
        if (_tripIsOn)
        {
            _tripIsOn = false;
            WaitForNextTrip();
        }
    }

    private void WaitForNextTrip()
    {
        _isSent = false;
        _isSentForPresent = false;
        _waitingSince = _time.GetTimestamp();
    }
}
