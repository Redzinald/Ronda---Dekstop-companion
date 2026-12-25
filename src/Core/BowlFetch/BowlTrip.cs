using Core.Animation;
using Core.Attention;
using Core.Chance;
using Core.Feeding;
using Core.Ground;
using Core.Hiding;
using Core.Interfaces;
using Core.Menu;
using Core.Pet;
using Core.Petting;
using Core.Rest;
using Core.Settings;
using Core.Snacks;
using Core.Stats;
using Core.Tricks;
using Core.Wander;

namespace Core.BowlFetch;

public class BowlTrip
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly WalkToSpot _walks;
    private readonly Feeding.Feeding _feeding;
    private readonly Stroking _stroking;
    private readonly Performing _performing;
    private readonly Snacking _snacking;
    private readonly Resting _resting;
    private readonly PetMenu _menu;
    private readonly FullscreenHiding _hiding;
    private readonly Hunger _hunger;
    private readonly Meters _meters;
    private readonly IIdleMonitor _idle;
    private readonly IMouseCursor _cursor;
    private readonly CurrentUserSettings _user;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private readonly Stride _stride;

    private long? _goneSince;
    private TimeSpan _goneFor;
    private int _walkInLoopsLeft;
    private bool _wasGrabbed;
    private bool _hasPutItDown;
    private Coordinates _dog = new(0, 0);
    private SpaceWithoutTaskbar _home = new(0, 0, 0, 0);
    private DogWindowDimensions _window = new(0, 0);

    public BowlTrip(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, WalkToSpot walks, Feeding.Feeding feeding, Stroking stroking, Performing performing, Snacking snacking, Resting resting, PetMenu menu, FullscreenHiding hiding, Hunger hunger, Meters meters, IIdleMonitor idle, IMouseCursor cursor, CurrentUserSettings user, TimeProvider time, RondaSettings settings, Random random)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _turning = turning;
        _walks = walks;
        _feeding = feeding;
        _stroking = stroking;
        _performing = performing;
        _snacking = snacking;
        _resting = resting;
        _menu = menu;
        _hiding = hiding;
        _hunger = hunger;
        _meters = meters;
        _idle = idle;
        _cursor = cursor;
        _user = user;
        _time = time;
        _settings = settings;
        _random = random;
        _stride = new Stride(clips);

        _player.FrameStarted += LeaveTheBowlOnTheLastFrame;
        _menu.Opened += StopWalkingSoon;
        _pet.Entered += state => _wasGrabbed |= state == PetState.Dragged && _feeding.HasHisBowl;
    }

    public bool WaitsQuietly => _feeding.HasHisBowl && _hasPutItDown;

    private bool WantsFood => _hunger.IsHungry && _hunger.IsMealDue && !_meters.IsTired;

    private bool IsFree => !_menu.IsOpen
        && !_hiding.IsHidden
        && _user.Value.WalksAround
        && _idle.IdleFor < _settings.PcInUseWithin;

    private bool IsAskedForSomething => _feeding.IsAsked || _stroking.IsAsked || _performing.IsBusy || _snacking.IsAsked || _resting.IsAsked;

    private bool StaysPut => _menu.IsOpen || _hiding.IsHidden || !_user.Value.WalksAround || !WantsFood || IsAskedForSomething;

    private int? CursorToFollow => StaysPut ? null : _cursor.GetPosition()?.X;

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea, DogWindowDimensions window)
    {
        _dog = position;
        _window = window;
        if (_pet.State != PetState.FetchingBowl)
        {
            _home = workArea;
        }

        if (_pet.State == PetState.Idle)
        {
            _feeding.HasHisBowl &= WantsFood;
            if (_feeding.HasHisBowl)
            {
                HaveItAgain();
            }
            else if (WantsFood && IsFree)
            {
                SetOff(everyWorkArea);
            }
        }

        if (_pet.State == PetState.FetchingBowl)
        {
            WalkOffAndComeBack();
        }

        if (_pet.State == PetState.WithBowl)
        {
            FollowYouAndAsk();
        }

        return _dog;
    }

    private void SetOff(IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea)
    {
        if (MonitorBeyond.NearestFreeSide(_home, _dog.X, _window, everyWorkArea) is not { } edge)
        {
            return;
        }

        _goneSince = null;
        _stride.Begin(_dog.X, edge);
        _player.ReplaceNext([.. _player.LookBackFirst, ClipNames.BowlHungry, ClipNames.StartWalk], ClipNames.WalkLoop);
        _pet.Handle(PetEvent.BowlTripStarted);
    }

    private void WalkOffAndComeBack()
    {
        if (_goneSince is { } since)
        {
            if (_time.GetElapsedTime(since) >= _goneFor)
            {
                ComeBack();
            }

            return;
        }

        if (_player.CurrentClip == ClipNames.BowlHungry)
        {
            _turning.Face(_stride.Direction);
        }

        MoveAlong();
        if (_home.RoomToward(_stride.Direction, _dog.X, _window) <= -_window.Width)
        {
            _dog = _dog with { X = _home.JustOutside(_stride.Direction, _window) };
            _goneSince = _time.GetTimestamp();
            _goneFor = _random.Between(_settings.BoneGoneMin, _settings.BoneGoneMax);
            _player.Play(ClipNames.BowlAskLook, ClipNames.BowlAskLook);
        }
    }

    private void ComeBack()
    {
        Facing inward = _stride.Direction == Facing.Left ? Facing.Right : Facing.Left;
        _feeding.HasHisBowl = true;
        _hasPutItDown = false;
        _wasGrabbed = false;
        _walkInLoopsLeft = _settings.BowlWalkInLoopsMin;
        _turning.Face(inward);
        _stride.Begin(_dog.X, inward);
        _player.Play(ClipNames.BowlWalkLoop, ClipNames.BowlAskLook);
        _pet.Handle(PetEvent.BowlFound);
    }

    private void HaveItAgain()
    {
        _player.ReplaceNext([_wasGrabbed ? ClipNames.BowlPutDown : ClipNames.BowlAskLook], ClipNames.BowlAskLook);
        _wasGrabbed = false;
        _pet.Handle(PetEvent.BowlFound);
    }

    private void FollowYouAndAsk()
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        if (clip is ClipNames.BowlWalkStart or ClipNames.BowlWalkLoop or ClipNames.BowlWalkStop)
        {
            _turning.Face(_stride.Direction);
            MoveAlong();
        }

        if (clip == ClipNames.BowlWalkLoop && frame == 0)
        {
            AdjustTheWalk();
        }
        else if (_clips.IsLastFrame(clip, frame))
        {
            GoOnAfter(clip);
        }
    }

    private void AdjustTheWalk()
    {
        _walkInLoopsLeft = Math.Max(0, _walkInLoopsLeft - 1);
        int loops = CursorToFollow is { } x
            ? _walks.RestOfTheWalkTo(x, _dog, _home, _window).Count(clip => clip == ClipNames.WalkLoop)
            : 0;
        _player.ReplaceNext([.. Enumerable.Repeat(ClipNames.BowlWalkLoop, Math.Max(loops, _walkInLoopsLeft)), ClipNames.BowlWalkStop]);
    }

    private void GoOnAfter(string clip)
    {
        if (clip is ClipNames.BowlWalkStop or ClipNames.BowlPickUp)
        {
            if (PlanToCursor(_settings.UnderCursorWithin) is { } plan)
            {
                _stride.Begin(_dog.X, plan.Facing);
                _player.ReplaceNext(plan.Clips.Select(WithTheBowl));
            }
            else
            {
                _player.ReplaceNext([ClipNames.BowlPutDown]);
            }
        }
        else if (clip == ClipNames.BowlPutDown)
        {
            _player.ReplaceNext([PickAsking()]);
        }
        else if (clip is ClipNames.BowlAskLook or ClipNames.BowlAskPaw)
        {
            _player.ReplaceNext([PlanToCursor(_settings.FollowsCursorPast) is null ? PickAsking() : ClipNames.BowlPickUp]);
        }
    }

    private WalkPlan? PlanToCursor(double furtherThan)
    {
        return CursorToFollow is { } x ? _walks.PlanTo(x, furtherThan, _dog, _home, _window) : null;
    }

    private string PickAsking()
    {
        return !_menu.IsOpen && _random.NextDouble() < _settings.BowlPawChance ? ClipNames.BowlAskPaw : ClipNames.BowlAskLook;
    }

    private void MoveAlong()
    {
        _stride.Step(_player.CurrentClip, _player.CurrentFrame);
        _dog = _dog with { X = _stride.XAfter(_stride.Moved, _window) };
    }

    private void StopWalkingSoon()
    {
        if (_pet.State != PetState.WithBowl)
        {
            return;
        }

        if (_player.CurrentClip == ClipNames.BowlWalkStart)
        {
            _player.ReplaceNext([ClipNames.BowlWalkStop]);
        }
        else if (_player.CurrentClip == ClipNames.BowlWalkLoop && IsAllOnHisMonitor())
        {
            _player.ReplaceNext([ClipNames.BowlWalkStop]);
            _player.EndAfterAnyOf(_settings.StopWalkCanFollowFrames);
        }
    }

    private bool IsAllOnHisMonitor()
    {
        return _home.RoomToward(Facing.Left, _dog.X, _window) >= 0 && _home.RoomToward(Facing.Right, _dog.X, _window) >= 0;
    }

    private void LeaveTheBowlOnTheLastFrame(string clip, int frame)
    {
        if (_pet.State != PetState.WithBowl || !_clips.IsLastFrame(clip, frame))
        {
            return;
        }

        _hasPutItDown |= clip == ClipNames.BowlPutDown;
        bool isStanding = clip is ClipNames.BowlPutDown or ClipNames.BowlAskLook or ClipNames.BowlAskPaw;
        bool makesWay = isStanding && IsAskedForSomething;
        bool isOver = !WantsFood && (isStanding || clip is ClipNames.BowlWalkStop or ClipNames.BowlPickUp);
        if (makesWay || isOver)
        {
            _feeding.HasHisBowl = makesWay;
            _player.ReplaceNext([], ClipNames.IdleLoop);
            _pet.Handle(PetEvent.BowlDone);
        }
    }

    private static string WithTheBowl(string walkClip)
    {
        return walkClip switch
        {
            ClipNames.StartWalk => ClipNames.BowlWalkStart,
            ClipNames.WalkLoop => ClipNames.BowlWalkLoop,
            ClipNames.StopWalk => ClipNames.BowlWalkStop,
            _ => walkClip,
        };
    }
}
