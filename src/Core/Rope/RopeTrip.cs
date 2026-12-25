using Core.Animation;
using Core.BoneFetch;
using Core.DragAndDrop;
using Core.Ground;
using Core.Hiding;
using Core.Interfaces;
using Core.Menu;
using Core.Pet;
using Core.Play;
using Core.Settings;
using Core.Stats;

namespace Core.Rope;

public class RopeTrip
{
    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly RopeSpot _spot;
    private readonly TugRope _rope;
    private readonly TugOfWar _tug;
    private readonly GrabAndDrop _grabAndDrop;
    private readonly BoneTrip _bone;
    private readonly PetMenu _menu;
    private readonly FullscreenHiding _hiding;
    private readonly Fetch _fetch;
    private readonly Meters _meters;
    private readonly IMouseCursor _mouse;
    private readonly IEscapeKey _escape;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly RopeWalks _walks;
    private readonly Stride _stride;

    private RopeStage _stage;
    private bool _isRequested;
    private long? _offeredSince;
    private long _droppedAt;
    private double _stretch = 1;
    private Coordinates _dog = new(0, 0);
    private SpaceWithoutTaskbar _home = new(0, 0, 0, 0);
    private DogWindowDimensions _window = new(0, 0);

    public RopeTrip(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, RopeSpot spot, TugRope rope, TugOfWar tug, GrabAndDrop grabAndDrop, BoneTrip bone, PetMenu menu, FullscreenHiding hiding, Fetch fetch, Meters meters, IMouseCursor mouse, IEscapeKey escape, TimeProvider time, RondaSettings settings)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _turning = turning;
        _spot = spot;
        _rope = rope;
        _tug = tug;
        _grabAndDrop = grabAndDrop;
        _bone = bone;
        _menu = menu;
        _hiding = hiding;
        _fetch = fetch;
        _meters = meters;
        _mouse = mouse;
        _escape = escape;
        _time = time;
        _settings = settings;
        _walks = new RopeWalks(clips, turning);
        _stride = new Stride(clips);

        grabAndDrop.RopePressed += TakeYourEnd;
        grabAndDrop.RopeReleased += LetGo;
        pet.Entered += state =>
        {
            if (state == PetState.Dragged)
            {
                BreakOff();
            }
        };
    }

    public bool IsOn => _stage != RopeStage.None;

    public bool IsInHand => _rope.IsInHand;

    private bool IsFree => !_bone.IsOn
        && !_menu.IsOpen
        && !_hiding.IsHidden
        && !_fetch.WantsBall
        && _player.IsIdling;

    private bool IsAllOnHisMonitor => _home.RoomToward(Facing.Left, _dog.X, _window) >= 0 && _home.RoomToward(Facing.Right, _dog.X, _window) >= 0;

    private bool HasWaitedLongEnough => _offeredSince is { } since && _time.GetElapsedTime(since) >= _settings.RopeOfferFor;

    private bool HasLainLongEnough => _stage == RopeStage.LiesForYou && _time.GetElapsedTime(_droppedAt) >= _settings.RopeLiesForYouFor;

    private bool CursorIsAboveHim => _mouse.GetPosition() is { } cursor && _rope.Space.ToSprite(cursor).Y < _settings.RopeUpAboveRow;

    public bool IsLyingUnder(Coordinates cursor)
    {
        return _spot.IsOnLyingRope(cursor, _window);
    }

    public void Request()
    {
        _isRequested = !IsOn;
    }

    public void LetGo()
    {
        if (!_rope.IsInHand)
        {
            return;
        }

        bool isTugging = _pet.State == PetState.Tugging;
        _dog = isTugging ? _tug.Dog : _dog;
        if (isTugging && _tug.IsInTheAir)
        {
            _rope.SlipFromHisMouth();
        }

        _rope.LetGo();
        if (!isTugging)
        {
            _stage = RopeStage.LiesOnTheFloor;
        }
        else if (_tug.IsInTheAir)
        {
            _stage = RopeStage.LiesOnTheFloor;
            Fall();
        }
        else
        {
            EndTheTug(ClipNames.TugWin, ClipNames.RopeHoldLoop);
        }
    }

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea, DogWindowDimensions window)
    {
        _dog = position;
        _window = window;
        _rope.SeeMonitors(everyWorkArea);
        if (_pet.State != PetState.Tugging)
        {
            _home = workArea;
        }

        _rope.Place(_dog, _home, _window);
        if (_rope.IsInHand && (_escape.WasPressed() || _hiding.IsHidden))
        {
            LetGo();
        }

        _isRequested &= _meters.WantsToPlay;
        if (_pet.State == PetState.Idle && IsOn)
        {
            GoOnAfterLanding();
        }
        else if (_pet.State == PetState.Idle && _isRequested && IsFree)
        {
            ThrowIt();
        }

        if (_pet.State == PetState.WithRope)
        {
            CarryOn();
        }
        else if (_pet.State == PetState.Tugging)
        {
            Tug(everyWorkArea);
        }

        _rope.Place(_dog, _home, _window);
        bool canBePlayed = _pet.State == PetState.WithRope && !_hiding.IsHidden;
        _spot.CanBeTaken = canBePlayed && _stage == RopeStage.HasIt && IsAllOnHisMonitor;
        _spot.Lying = canBePlayed && _stage == RopeStage.LiesForYou ? _rope.OnScreen : [];
        return _dog;
    }

    private void ThrowIt()
    {
        _isRequested = false;
        _stage = RopeStage.LiesOnTheFloor;
        Facing toward = _home.SideWithMoreRoom(_dog.X, _window);
        _turning.Face(toward);
        _rope.Throw(toward);
        _pet.Handle(PetEvent.RopeFound);
    }

    private void CarryOn()
    {
        _dog = _dog with { Y = _rope.Space.StandingTop };
        switch (_stage)
        {
            case RopeStage.HasIt:
                BringItToYou();
                break;
            case RopeStage.DroppingIt:
                DropIt();
                break;
            case RopeStage.LiesForYou when HasLainLongEnough:
                EndTheTrip();
                _pet.Handle(PetEvent.RopeDone);
                break;
            case RopeStage.YouTookIt:
                TakeTheOtherEnd();
                break;
            case RopeStage.LiesOnTheFloor when _rope.LiesStill && _player.IsIdling:
                RunToIt();
                break;
            case RopeStage.RunningToIt:
                PickItUp();
                break;
            default:
                MoveOnlyIn(ClipNames.TugSlip, ClipNames.StartWalk, ClipNames.WalkLoop, ClipNames.StopWalk);
                break;
        }
    }

    private void BringItToYou()
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        if (_rope.IsOut && _spot.IsInTheStrip)
        {
            _rope.PutAway();
        }

        if (clip is ClipNames.RopeTrotStart or ClipNames.RopeTrotLoop or ClipNames.RopeTrotStop)
        {
            _turning.Face(_stride.Direction);
            MoveAlong();
        }
        else
        {
            MoveOnlyIn(ClipNames.TugWin, ClipNames.RopePick);
        }

        if (clip == ClipNames.RopeTrotLoop && frame == 0)
        {
            AdjustTheTrot();
        }
        else if (_clips.IsLastFrame(clip, frame))
        {
            GoOnAfter(clip);
        }
    }

    private void AdjustTheTrot()
    {
        int loops = !_menu.IsOpen && _mouse.GetPosition() is { } cursor ? _walks.TrotsLeft(cursor.X, _dog, _home, _window) : 0;
        _player.ReplaceNext([.. Enumerable.Repeat(ClipNames.RopeTrotLoop, loops), ClipNames.RopeTrotStop]);
    }

    private void GoOnAfter(string clip)
    {
        switch (clip)
        {
            case ClipNames.RopeOfferStart or ClipNames.RopeOfferLoop:
                StopOfferingIf(CursorIsAboveHim, ClipNames.RopeOfferEnd, [ClipNames.BallDrop]);
                break;
            case ClipNames.RopeOfferUpStart or ClipNames.RopeOfferUpLoop:
                StopOfferingIf(!CursorIsAboveHim, ClipNames.RopeOfferUpEnd, [ClipNames.RopeOfferUpEnd, ClipNames.RopeOfferStart, ClipNames.BallDrop]);
                break;
            case ClipNames.RopeTrotStop or ClipNames.RopeHoldLoop or ClipNames.RopeOfferEnd or ClipNames.RopeOfferUpEnd or ClipNames.RopePick or ClipNames.TugWin:
                DecideWhatNext();
                break;
        }
    }

    private void StopOfferingIf(bool cursorChangedHeight, string end, IReadOnlyList<string> drop)
    {
        if (HasWaitedLongEnough && !_menu.IsOpen)
        {
            _stage = RopeStage.DroppingIt;
            _player.ReplaceNext(drop, ClipNames.IdleLoop);
        }
        else if (cursorChangedHeight || WalkToYou() is not null)
        {
            _player.ReplaceNext([end], ClipNames.RopeHoldLoop);
        }
    }

    private RopeWalk? WalkToYou()
    {
        return !_menu.IsOpen && _mouse.GetPosition() is { } cursor ? _walks.ToOffer(cursor.X, _settings.FollowsCursorPast, _dog, _home, _window) : null;
    }

    private void DecideWhatNext()
    {
        RopeWalk? walk = WalkToYou();
        if (walk is { Clips.Count: > 0 })
        {
            _offeredSince = null;
            SetOutToward(walk.Facing);
            _player.ReplaceNext(walk.Clips, ClipNames.RopeHoldLoop);
            return;
        }

        if (walk is not null)
        {
            _turning.Face(walk.Facing);
        }

        _offeredSince ??= _time.GetTimestamp();
        if (CursorIsAboveHim)
        {
            _player.ReplaceNext([ClipNames.RopeOfferUpStart], ClipNames.RopeOfferUpLoop);
        }
        else
        {
            _player.ReplaceNext([ClipNames.RopeOfferStart], ClipNames.RopeOfferLoop);
        }
    }

    private void DropIt()
    {
        if (_player.CurrentClip != ClipNames.BallDrop)
        {
            return;
        }

        _stage = RopeStage.LiesForYou;
        _droppedAt = _time.GetTimestamp();
        _rope.FallFromHisMouth(MouthIn(_clips.BallPointOf(ClipNames.BallDrop, 0)!));
    }

    private void TakeTheOtherEnd()
    {
        if (!_player.IsIdling)
        {
            return;
        }

        if (_rope.IsHandBehindHim)
        {
            _turning.Face(_turning.Facing.Opposite());
        }

        SpritePoint mouth = MouthIn(_clips.RopePointOf(ClipNames.TugStart, 0)!);
        SpritePoint hand = _rope.Hand;
        bool isWithinReach = double.Hypot(hand.X - mouth.X, hand.Y - mouth.Y) <= _settings.RopeLength;
        if (!isWithinReach || hand.Y > mouth.Y + _settings.RopeBitesBelow)
        {
            return;
        }

        _stage = RopeStage.HasIt;
        _offeredSince = null;
        _pet.Handle(PetEvent.TugStarted);
        _tug.Begin(_dog, _window);
        _rope.TakeOut();
    }

    private SpritePoint MouthIn(SpritePoint inFrame)
    {
        SpritePoint topLeft = _rope.Space.ToSprite(_dog);
        return new SpritePoint(topLeft.X + _turning.Facing.InFrame(inFrame.X), topLeft.Y + inFrame.Y);
    }

    private void RunToIt()
    {
        if (!_rope.LiesOn(_home))
        {
            _stage = RopeStage.LiesForYou;
            _droppedAt = _time.GetTimestamp();
            return;
        }

        if (_walks.ToMakeRoom(_rope.MiddleX, _dog, _home, _window) is { } away)
        {
            SetOutToward(away.Facing);
            _turning.Face(away.Facing);
            _player.Play(away.Clips[0], ClipNames.IdleLoop);
            _player.PlayNext(away.Clips.Skip(1));
            MoveAlong();
            return;
        }

        RopeWalk walk = _walks.ToPickUp(_rope.MiddleX, _dog, _home, _window);
        _stage = RopeStage.RunningToIt;
        SetOutToward(walk.Facing);
        _stretch = walk.Stretch;
        _turning.Face(walk.Facing);
        _player.Play(walk.Clips[0], ClipNames.RopeHoldLoop);
        _player.PlayNext(walk.Clips.Skip(1));
        MoveAlong();
    }

    private void PickItUp()
    {
        if (_player.CurrentClip == ClipNames.RopePick && _clips.RopePointOf(ClipNames.RopePick, _player.CurrentFrame) is not null)
        {
            _stretch = 1;
            _stage = RopeStage.HasIt;
            _offeredSince = null;
            _rope.PutAway();
        }

        MoveAlong();
    }

    private void TakeYourEnd()
    {
        if (_pet.State != PetState.WithRope || _stage is not (RopeStage.HasIt or RopeStage.LiesForYou))
        {
            return;
        }

        // Asked once here, to forget an Esc pressed before this tug.
        _ = _escape.WasPressed();
        if (_stage == RopeStage.LiesForYou)
        {
            _stage = RopeStage.YouTookIt;
            _rope.TakeOffTheFloor();
            return;
        }

        _stage = RopeStage.HasIt;
        _offeredSince = null;
        _rope.Place(_dog, _home, _window);
        _rope.TakeOut();
        _pet.Handle(PetEvent.TugStarted);
        _tug.Begin(_dog, _window);
    }

    private void Tug(IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea)
    {
        _dog = _tug.Step(everyWorkArea);
        _home = _rope.Home;
        if (_tug.End == TugEnd.None)
        {
            return;
        }

        _stage = RopeStage.YouHaveIt;
        _rope.SlipFromHisMouth();
        if (_tug.End == TugEnd.Lifted)
        {
            Fall();
        }
        else
        {
            EndTheTug(ClipNames.TugSlip, ClipNames.IdleLoop);
        }
    }

    private void EndTheTug(string clip, string thenLoop)
    {
        SetOutToward(_turning.Facing);
        _pet.Handle(PetEvent.TugDone);
        _player.Play(clip, thenLoop);
        MoveAlong();
    }

    private void Fall()
    {
        _grabAndDrop.Drop(_dog);
        _player.Play(ClipNames.FallLoop, ClipNames.FallLoop);
    }

    private void GoOnAfterLanding()
    {
        if (_stage == RopeStage.HasIt)
        {
            _player.ReplaceNext([], ClipNames.RopeHoldLoop);
        }

        _pet.Handle(PetEvent.RopeFound);
    }

    private void SetOutToward(Facing direction)
    {
        _stretch = 1;
        _stride.Begin(_dog.X, direction);
    }

    private void MoveOnlyIn(params string[] clips)
    {
        if (!clips.Contains(_player.CurrentClip))
        {
            return;
        }

        MoveAlong();
        _dog = _dog with { X = Math.Clamp(_dog.X, _home.X, Math.Max(_home.X, _home.Right - _window.Width)) };
    }

    private void MoveAlong()
    {
        _stride.Step(_player.CurrentClip, _player.CurrentFrame, _stretch);
        _dog = _dog with { X = _stride.XAfter(_stride.Moved, _window) };
    }

    private void BreakOff()
    {
        if (_rope.IsInHand)
        {
            _rope.LetGo();
        }

        if (_stage is RopeStage.HasIt or RopeStage.DroppingIt)
        {
            _stage = RopeStage.HasIt;
            _offeredSince = null;
            _rope.HangFromHisMouth();
        }
        else if (_stage is RopeStage.YouHaveIt or RopeStage.YouTookIt or RopeStage.LiesForYou or RopeStage.RunningToIt)
        {
            _stage = RopeStage.LiesOnTheFloor;
        }
    }

    private void EndTheTrip()
    {
        _stage = RopeStage.None;
        _rope.PutAway();
    }
}
