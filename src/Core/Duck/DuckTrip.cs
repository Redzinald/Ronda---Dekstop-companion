using Core.Animation;
using Core.BoneFetch;
using Core.Chance;
using Core.DragAndDrop;
using Core.Ground;
using Core.Hiding;
using Core.Menu;
using Core.Pet;
using Core.Play;
using Core.Rope;
using Core.Settings;
using Core.Stats;

namespace Core.Duck;

public class DuckTrip
{
    private const int NudgeTouchesFrame = 6;
    private const int WowHoldFromFrame = 6;
    private const int WowHoldToFrame = 8;
    private const int SitUpWhenThrownFrame = 5;

    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly SqueakyDuck _duck;
    private readonly DuckSpot _spot;
    private readonly DuckPlay _play;
    private readonly BoneTrip _bone;
    private readonly PetMenu _menu;
    private readonly FullscreenHiding _hiding;
    private readonly Fetch _fetch;
    private readonly Meters _meters;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private readonly DuckWalks _walks;
    private readonly ShuffledBag<DuckGame> _games;
    private readonly ShuffledBag<DuckApproach> _openings;
    private readonly ShuffledBag<DuckApproach> _approaches;
    private readonly HeadTilt _head;
    private readonly Stride _stride;

    private DuckStage _stage;
    private bool _isRequested;
    private bool _wasTouched;
    private DuckApproach? _approach;
    private int _squeezes;
    private int _chomps;
    private int _chompsDone;
    private long _touchedAt;
    private double _stretch = 1;
    private Coordinates _dog = new(0, 0);
    private SpaceWithoutTaskbar _home = new(0, 0, 0, 0);
    private DogWindowDimensions _window = new(0, 0);
    private RopeSpace _space = new(0, 1);
    private SpritePoint _mouth = new(0, 0);

    public DuckTrip(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, SqueakyDuck duck, DuckSpot spot, DuckPlay play, GrabAndDrop grabAndDrop, BoneTrip bone, PetMenu menu, FullscreenHiding hiding, Fetch fetch, Meters meters, TimeProvider time, RondaSettings settings, Random random)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _turning = turning;
        _duck = duck;
        _spot = spot;
        _play = play;
        _bone = bone;
        _menu = menu;
        _hiding = hiding;
        _fetch = fetch;
        _meters = meters;
        _time = time;
        _settings = settings;
        _random = random;
        _walks = new DuckWalks(clips, settings);
        _games = new ShuffledBag<DuckGame>(random);
        _openings = new ShuffledBag<DuckApproach>(random);
        _approaches = new ShuffledBag<DuckApproach>(random);
        _head = new HeadTilt(settings);
        _stride = new Stride(clips);

        grabAndDrop.DuckPressed += duck.Press;
        grabAndDrop.DuckReleased += duck.Release;
        duck.Touched += NoticeTheTouch;
        duck.TakenFromHim += Give;
        pet.Entered += state =>
        {
            if (state == PetState.Dragged && _duck.IsInHisMouth)
            {
                LetItOut(0, 0, 0);
            }
        };
    }

    public bool IsOn => _stage != DuckStage.None;

    private bool IsFree => !_bone.IsOn
        && !_menu.IsOpen
        && !_hiding.IsHidden
        && !_fetch.WantsBall
        && _player.IsIdling;

    // Every plan ends in this loop, so its first frame means the plan is through. It's replaced before it shows.
    private bool IsThrough => _player.CurrentClip == ClipNames.DuckHoldLoop;

    private bool WasJustTouched => _duck.IsPressed || _time.GetElapsedTime(_touchedAt) < _settings.DuckWowFor;

    private bool AnswersASqueeze => _duck.IsInHisMouth && IsThrough && _stage != DuckStage.Answering;

    public void Request()
    {
        _isRequested = !IsOn;
    }

    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, DogWindowDimensions window)
    {
        _dog = position;
        _window = window;
        if (_duck.IsPressed && _hiding.IsHidden)
        {
            _duck.Release();
        }

        _play.IsHeld = _duck.IsPressed;
        _play.Step();
        _isRequested &= _meters.WantsToPlay;
        if (_pet.State == PetState.PlayingWithDuck)
        {
            SeeTheRoom(workArea);
            MoveAlong();
            CarryOn();
        }
        else if (_pet.State == PetState.Idle && IsOn)
        {
            GoOnAfterLanding(workArea);
        }
        else if (_pet.State == PetState.Idle && _isRequested && IsFree)
        {
            SeeTheRoom(workArea);
            ThrowIt();
        }

        RememberTheMouth();
        _spot.CanBePressed = _pet.State == PetState.PlayingWithDuck && _duck.IsInHisMouth && !_hiding.IsHidden;
        return _dog;
    }

    private void SeeTheRoom(SpaceWithoutTaskbar workArea)
    {
        _home = workArea;
        _space = new RopeSpace(GroundPlacement.TopTouchingGround(workArea, _window), _window.Scale);
        _duck.SetRoom(_space, WallsOf(workArea));
    }

    private DuckWalls WallsOf(SpaceWithoutTaskbar workArea)
    {
        int standingTop = GroundPlacement.TopTouchingGround(workArea, _window);
        return new DuckWalls(workArea.X / _window.Scale, workArea.Right / _window.Scale, (workArea.Y - standingTop) / _window.Scale, SpriteFacts.StandingBottomRow);
    }

    private void ThrowIt()
    {
        _isRequested = false;
        _approach = _openings.Next();
        _wasTouched = false;
        _play.Start();
        _turning.Face(_home.SideWithMoreRoom(_dog.X, _window));
        _mouth = InTheRoom(_clips.DuckPointOf(ClipNames.DuckHoldLoop, 0)!);
        _dog = _dog with { Y = _space.StandingTop };
        LetItOut(
            _turning.Facing.Sign() * _random.Between(_settings.DuckThrowSideMin, _settings.DuckThrowSideMax),
            -_random.Between(_settings.DuckThrowUpMin, _settings.DuckThrowUpMax),
            0);
        _pet.Handle(PetEvent.DuckPlayStarted);
        ChaseIt();
    }

    private void GoOnAfterLanding(SpaceWithoutTaskbar workArea)
    {
        if (!_duck.Holds(WallsOf(workArea)))
        {
            _duck.PutAway();
            _stage = DuckStage.None;
            return;
        }

        SeeTheRoom(workArea);
        _stage = DuckStage.Deciding;
        _wasTouched = false;
        _stretch = 1;
        _stride.Begin(_dog.X, _turning.Facing);
        _player.ReplaceNext([], ClipNames.DuckHoldLoop);
        _pet.Handle(PetEvent.DuckPlayStarted);
    }

    private void CarryOn()
    {
        if (IsThrough && _stage == DuckStage.Playing && !_duck.IsInHisMouth)
        {
            _turning.Face(_turning.Facing.Opposite());
        }

        if (StopWhenLeftAlone() || BreakOffWhenTouched())
        {
            return;
        }

        switch (_stage)
        {
            case DuckStage.Watching:
                Watch();
                break;
            case DuckStage.Sniffing:
                NudgeIt();
                break;
            case DuckStage.Pouncing:
                Pounce();
                break;
            case DuckStage.Playing:
                GoOnPlaying();
                break;
            case DuckStage.Answering:
                KeepAnswering();
                break;
            case DuckStage.Chasing or DuckStage.Deciding or DuckStage.Proud when IsThrough:
                DecideWhatNext();
                break;
        }
    }

    private bool StopWhenLeftAlone()
    {
        if (!_play.IsOver || !IsThrough)
        {
            return false;
        }

        _stage = DuckStage.None;
        _duck.PutAway();
        _player.Play(ClipNames.IdleLoop, ClipNames.IdleLoop);
        _pet.Handle(PetEvent.DuckPlayDone);
        return true;
    }

    private void NoticeTheTouch()
    {
        _play.Touch();
        _touchedAt = _time.GetTimestamp();
        if (_duck.IsInHisMouth)
        {
            _squeezes++;
        }
        else
        {
            _wasTouched = true;
            _head.Hear();
        }
    }

    private bool BreakOffWhenTouched()
    {
        if (_squeezes > 0 && AnswersASqueeze)
        {
            _chompsDone = 0;
            _chomps = 0;
            _stage = DuckStage.Answering;
            Start(_turning.Facing, [ClipNames.DuckWow]);
        }

        bool wasTouched = _wasTouched;
        _wasTouched = false;
        bool isInTheAir = _stage == DuckStage.Pouncing && _player.CurrentClip == ClipNames.DuckDive;
        if (!wasTouched || _duck.IsInHisMouth || _stage == DuckStage.Watching || isInTheAir)
        {
            return false;
        }

        _approach = null;
        if (_player.CurrentClip is ClipNames.StartRun or ClipNames.RunLoop)
        {
            _stage = DuckStage.Deciding;
            Start(_turning.Facing, [ClipNames.StopRun]);
        }
        else
        {
            DecideWhatNext();
        }

        return true;
    }

    private void DecideWhatNext()
    {
        if (_duck.IsInHisMouth)
        {
            PlayAGame();
        }
        else if (_duck.IsPressed)
        {
            _stage = DuckStage.Watching;
            Start(TowardTheDuck(), [ClipNames.DuckSit]);
        }
        else if (!_duck.IsAtRest)
        {
            ChaseIt();
        }
        else
        {
            GoForIt();
        }
    }

    private void GoForIt()
    {
        _approach ??= _approaches.Next();
        if (_approach == DuckApproach.Sniff)
        {
            GoAndSniff();
        }
        else
        {
            HuntIt(_stage == DuckStage.Chasing);
        }
    }

    private void ChaseIt()
    {
        bool isCrouched = _stage == DuckStage.Chasing;
        _stage = DuckStage.Chasing;
        DuckWalk run = _walks.ToWhereItStops(_duck.StopsAtX, _dog, _window);
        if (run.Clips.Count == 0 && isCrouched)
        {
            Start(run.Facing, [ClipNames.DuckStalkStart], fromFrame: _clips.FramesOf(ClipNames.DuckStalkStart) - 1);
        }
        else
        {
            Start(run.Facing, [.. run.Clips, ClipNames.DuckStalkStart], run.Stretch);
        }
    }

    private void GoAndSniff()
    {
        if (_walks.ToSniff(_duck.X, _dog, _window) is not { } walk)
        {
            MakeRoom();
            return;
        }

        _stage = DuckStage.Sniffing;
        int sniffs = _random.Next(_settings.DuckSniffLoopsMin, _settings.DuckSniffLoopsMax + 1);
        Start(walk.Facing, [.. walk.Clips, ClipNames.DuckSniffStart, .. Enumerable.Repeat(ClipNames.DuckSniffLoop, sniffs), ClipNames.DuckNudge, ClipNames.DuckSpook], walk.Stretch);
    }

    private void NudgeIt()
    {
        if (_player.CurrentClip == ClipNames.DuckSniffStart)
        {
            _stretch = 1;
        }
        else if (_player.CurrentClip == ClipNames.DuckNudge && _player.CurrentFrame == NudgeTouchesFrame)
        {
            _approach = _random.Next(2) == 0 ? DuckApproach.Dive : DuckApproach.RunAndGrab;
            _duck.Nudge();
        }
        else if (IsThrough)
        {
            HuntIt(isCrouched: true);
        }
    }

    private void HuntIt(bool isCrouched)
    {
        if (_walks.ToPounce(_duck.X, _approach ?? DuckApproach.Stalk, isCrouched, _random.NextDouble() < _settings.DuckWiggleChance, _dog, _window) is not { } walk)
        {
            MakeRoom();
            return;
        }

        bool isRun = walk.Clips[^1] == ClipNames.StopRun;
        _stage = isRun ? DuckStage.Deciding : DuckStage.Pouncing;
        bool divesAtOnce = walk.Clips[0] == ClipNames.DuckDive;
        Start(walk.Facing, walk.Clips, divesAtOnce ? _walks.DiveStretch(_duck.X, walk.Facing, _dog, _window) : walk.Stretch);
    }

    private void MakeRoom()
    {
        if (_walks.ToMakeRoom(_duck.X, _dog, _home, _window) is { } away)
        {
            _stage = DuckStage.Deciding;
            Start(away.Facing, away.Clips, away.Stretch);
            return;
        }

        _stage = DuckStage.Pouncing;
        DuckWalk pick = _walks.PickOnTheSpot(_duck.X, _dog, _window);
        Start(pick.Facing, pick.Clips, pick.Stretch);
    }

    private void Pounce()
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        if (clip == ClipNames.DuckDive && frame == 0)
        {
            _stretch = _walks.DiveStretch(_duck.X, _turning.Facing, _dog, _window);
        }

        if (IsThrough)
        {
            DecideWhatNext();
        }
        else if (clip is ClipNames.DuckDive or ClipNames.DuckPick && _clips.CatchFrameOf(clip) == frame)
        {
            CatchIt(clip, frame);
        }
    }

    private void CatchIt(string clip, int frame)
    {
        _stretch = 1;
        SpritePoint mouth = InTheRoom(_clips.DuckPointOf(clip, frame)!);
        bool isOnIt = _duck.Place == DuckPlace.Loose
            && !_duck.IsPressed
            && double.Hypot(mouth.X - _duck.X, mouth.Y - _duck.Y) <= _settings.DuckCatchWithin;
        if (isOnIt || (clip == ClipNames.DuckPick && _duck.IsAtRest))
        {
            _approach = null;
            _squeezes = 0;
            _duck.Catch(_turning.Facing);
            return;
        }

        _stage = DuckStage.Deciding;
        Start(_turning.Facing, [ClipNames.Land]);
    }

    private void Watch()
    {
        if (_player.CurrentClip == ClipNames.DuckSit)
        {
            return;
        }

        bool isThrown = !_duck.IsPressed && !_duck.IsAtRest;
        bool isQuiet = !_duck.IsPressed && _time.GetElapsedTime(_touchedAt) >= _settings.DuckSitsFor;
        if (isThrown || isQuiet)
        {
            _stage = DuckStage.Deciding;
            Start(TowardTheDuck(), [ClipNames.DuckSitUp], fromFrame: isThrown ? SitUpWhenThrownFrame : 0);
        }
        else if (_head.IsTilted)
        {
            Start(TowardTheDuck(), [ClipNames.DuckTilt], fromFrame: _head.NextFrame());
        }
        else if (_player.CurrentClip != ClipNames.DuckSitLoop)
        {
            Start(TowardTheDuck(), [ClipNames.DuckSitLoop]);
        }
    }

    private void PlayAGame()
    {
        _stage = DuckStage.Playing;
        switch (_games.Next())
        {
            case DuckGame.Pull:
                Start(_turning.Facing, [ClipNames.DuckPull]);
                break;
            case DuckGame.Roll:
                Start(_turning.Facing, [ClipNames.DuckRoll, ClipNames.DuckGetUp]);
                break;
            case DuckGame.Dig:
                Start(FacingWithRoomBehind(0), [ClipNames.DuckPutDown, ClipNames.DuckDig, ClipNames.HappyTurn]);
                break;
            case DuckGame.SitOn:
                Start(FacingWithRoomBehind(_clips.DistanceOf(ClipNames.DuckSitOn)), [ClipNames.DuckSitOn, ClipNames.HappyTurn]);
                break;
        }
    }

    private Facing FacingWithRoomBehind(double roomAhead)
    {
        Facing facing = _home.SideWithMoreRoom(_dog.X, _window).Opposite();
        double ahead = _home.RoomToward(facing, _dog.X, _window) / _window.Scale;
        return ahead < roomAhead ? facing.Opposite() : facing;
    }

    private void GoOnPlaying()
    {
        string clip = _player.CurrentClip;
        if (IsThrough)
        {
            DecideWhatNext();
        }
        else if (_duck.IsInHisMouth && _clips.DuckLeavesFrameOf(clip) == _player.CurrentFrame)
        {
            _squeezes = 0;
            RememberTheMouth();
            Squirt(clip);
        }
    }

    private void Squirt(string clip)
    {
        (double side, double up) = clip == ClipNames.DuckDig
            ? (_random.Between(_settings.DuckDigSideMin, _settings.DuckDigSideMax), _random.Between(_settings.DuckDigUpMin, _settings.DuckDigUpMax))
            : (_random.Between(_settings.DuckSitOnSideMin, _settings.DuckSitOnSideMax), _random.Between(_settings.DuckSitOnUpMin, _settings.DuckSitOnUpMax));
        LetItOut(-_turning.Facing.Sign() * side, -up, -_turning.Facing.Sign() * _clips.DuckAngleOf(clip, _player.CurrentFrame));
    }

    private void KeepAnswering()
    {
        int most = _settings.DuckChompsMost - _chompsDone;
        _chomps = Math.Min(_chomps + _squeezes, most);
        _squeezes = 0;
        if (_player.CurrentClip == ClipNames.DuckWow && _player.CurrentFrame > WowHoldToFrame && WasJustTouched)
        {
            Start(_turning.Facing, [ClipNames.DuckWow], fromFrame: WowHoldFromFrame);
        }
        else if (IsThrough && _chomps > 0)
        {
            _chomps--;
            _chompsDone++;
            Start(_turning.Facing, [ClipNames.DuckChomp]);
        }
        else if (IsThrough)
        {
            _stage = DuckStage.Proud;
            Start(_turning.Facing, [ClipNames.DuckProud]);
        }
    }

    private void Give()
    {
        _squeezes = 0;
        _wasTouched = false;
        _duck.Face(_turning.Facing);
        _spot.CanBePressed = false;
        _stage = DuckStage.Deciding;
        Start(_turning.Facing, [ClipNames.DuckGive], fromFrame: 1);
    }

    private void LetItOut(double speedX, double speedY, double angle)
    {
        _duck.Throw(_mouth, angle, _turning.Facing, speedX, speedY);
    }

    private void RememberTheMouth()
    {
        if (_pet.State == PetState.PlayingWithDuck && _clips.DuckPointOf(_player.CurrentClip, _player.CurrentFrame) is { } point)
        {
            _mouth = InTheRoom(point);
            if (_duck.IsInHisMouth)
            {
                _duck.CarryAt(_mouth, _turning.Facing);
            }
        }
    }

    private SpritePoint InTheRoom(SpritePoint inFrame)
    {
        SpritePoint topLeft = _space.ToSprite(_dog);
        return new SpritePoint(topLeft.X + _turning.Facing.InFrame(inFrame.X), topLeft.Y + inFrame.Y);
    }

    private Facing TowardTheDuck()
    {
        double past = _duck.X - (_space.ToSprite(_window.CenterOf(_dog)).X);
        return Math.Abs(past) <= _settings.DuckTurnsPast ? _turning.Facing
            : past < 0 ? Facing.Left
            : Facing.Right;
    }

    private void Start(Facing facing, IReadOnlyList<string> clips, double stretch = 1, int fromFrame = 0)
    {
        _turning.Face(facing);
        _stretch = stretch;
        _stride.Begin(_dog.X, facing);
        _player.Play(clips[0], ClipNames.DuckHoldLoop, fromFrame);
        _player.PlayNext(clips.Skip(1));
        _stride.Step(clips[0], fromFrame, stretch);
    }

    private void MoveAlong()
    {
        string clip = _player.CurrentClip;
        int frame = _player.CurrentFrame;
        _stride.Step(clip, frame, _stretch);
        double risen = clip == ClipNames.DuckDive ? Enumerable.Range(0, frame).Sum(each => _clips.RiseOf(clip, each)) : 0;
        int x = Math.Clamp(_stride.XAfter(_stride.Moved, _window), _home.X, Math.Max(_home.X, _home.Right - _window.Width));
        _dog = new Coordinates(x, _space.StandingTop - _window.ToScreen(risen));
    }
}
