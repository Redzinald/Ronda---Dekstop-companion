using Core.Animation;
using Core.Ground;
using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Rope;

public class TugOfWar
{
    private const double LongestFrame = 0.1;
    private const double TouchesTheFloorWithin = 2;

    private readonly PetStateMachine _pet;
    private readonly ClipPlayer _player;
    private readonly ClipCatalog _clips;
    private readonly Turning _turning;
    private readonly TugRope _rope;
    private readonly IMouseCursor _mouse;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly Random _random;
    private readonly TugRules _rules;

    private TugMode _mode;
    private int _framesLeft;
    private bool _isShaking;
    private bool _hasPulled;
    private double _framesInAir;
    private double _slid;
    private double _tugSpeed;
    private double? _handBefore;
    private long _startedAt;
    private long _followedAt;
    private double _pullX;
    private double _pullY;
    private double _x;
    private double _row;
    private double _pulledAcross;
    private int _farthestLeft;
    private int _farthestRight;
    private Coordinates _dog = new(0, 0);
    private DogWindowDimensions _window = new(0, 0);

    public TugOfWar(PetStateMachine pet, ClipPlayer player, ClipCatalog clips, Turning turning, TugRope rope, IMouseCursor mouse, TimeProvider time, RondaSettings settings, Random random)
    {
        _pet = pet;
        _player = player;
        _clips = clips;
        _turning = turning;
        _rope = rope;
        _mouse = mouse;
        _time = time;
        _settings = settings;
        _random = random;
        _rules = new TugRules(settings);

        player.Ticked += () => _ = Follow();
    }

    public event Action<Coordinates>? HeMoved;

    public TugEnd End { get; private set; }

    public Coordinates Dog => _dog;

    public bool IsInTheAir => _mode == TugMode.Hang || _row < -TouchesTheFloorWithin;

    private bool IsHandUp => _rope.Hand.Y < _settings.RopeUpAboveRow;

    private string Loop => IsHandUp ? ClipNames.TugUpLoop : ClipNames.TugLoop;

    private string Shake => IsHandUp ? ClipNames.TugUpShake : ClipNames.TugShake;

    public void Begin(Coordinates dog, DogWindowDimensions window)
    {
        _dog = dog;
        _window = window;
        _x = dog.X / window.Scale;
        _row = (dog.Y - _rope.Space.StandingTop) / window.Scale;
        _pulledAcross = 0;
        _farthestLeft = _rope.Home.X;
        _farthestRight = _rope.Home.Right - window.Width;
        _followedAt = _time.GetTimestamp();
        End = TugEnd.None;
        _mode = TugMode.Loop;
        _framesLeft = 0;
        _isShaking = false;
        _hasPulled = false;
        _framesInAir = 0;
        _slid = 0;
        _tugSpeed = 0;
        _handBefore = null;
        _pullX = 0;
        _pullY = 0;
        _startedAt = _time.GetTimestamp();
        _player.Play(ClipNames.TugStart, Loop);
    }

    public Coordinates Step(IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea)
    {
        LetHimOntoTheNextMonitor(everyWorkArea);
        if (_player.CurrentClip == ClipNames.TugStart || _rope.Mouth is not { } mouth)
        {
            return _dog;
        }

        TurnToTheHand();
        ShakeNowAndThen();
        ChooseWhatToDo(_rope.Mouth ?? mouth);
        CheckWhetherHeLosesIt();
        return _dog;
    }

    public RopeLook? Follow()
    {
        TimeSpan passed = _time.GetElapsedTime(_followedAt);
        _followedAt = _time.GetTimestamp();
        if (_pet.State == PetState.Tugging && _rope.IsInHand && _rope.Mouth is { } mouth)
        {
            PullTheCursor(mouth, passed < _settings.TickInterval ? passed : _settings.TickInterval);
            FeelHardTugs(mouth, Math.Min(passed.TotalSeconds, LongestFrame));
            MoveHim(Math.Min(passed.TotalSeconds, LongestFrame));
        }

        return _rope.Follow(passed);
    }

    private void TurnToTheHand()
    {
        if (_mode == TugMode.Hang)
        {
            TurnAroundHisMouth();
            return;
        }

        if (_rope.IsHandBehindHim)
        {
            _turning.Face(_turning.Facing.Opposite());
        }
    }

    private void TurnAroundHisMouth()
    {
        Facing before = _turning.Facing;
        _turning.Follow(_rope.Cursor.X, _window);
        if (_turning.Facing == before || _clips.RopePointOf(_player.CurrentClip, _player.CurrentFrame) is not { } inFrame)
        {
            return;
        }

        _x = OnTheMonitors(_x + before.InFrame(inFrame.X) - _turning.Facing.InFrame(inFrame.X));
        _dog = _rope.Space.ToScreen(new SpritePoint(_x, _row));
        _rope.MoveWithHim(_dog);
    }

    private void ShakeNowAndThen()
    {
        if (_player.CurrentFrame != 0 || _player.CurrentClip is not (ClipNames.TugLoop or ClipNames.TugUpLoop))
        {
            return;
        }

        if (_mode == TugMode.Shake)
        {
            _mode = TugMode.Loop;
            _isShaking = false;
        }
        else if (_hasPulled)
        {
            _isShaking = _random.NextDouble() < _settings.RopeShakeChance;
        }

        _hasPulled = true;
    }

    private void ChooseWhatToDo(SpritePoint mouth)
    {
        _framesLeft = Math.Max(0, _framesLeft - 1);
        TugMode next = _rules.Choose(new TugMoment(_rope.Hand, mouth, _pulledAcross, _isShaking, _mode, _framesLeft));
        if (next == TugMode.Back && (_turning.Facing == Facing.Left ? _dog.X >= _farthestRight : _dog.X <= _farthestLeft))
        {
            next = TugMode.Loop;
        }

        if (next != _mode)
        {
            ChangeTo(next);
        }
        else if (_mode == TugMode.Loop && _player.CurrentClip != Loop)
        {
            _player.SwapLoop(Loop);
        }
        else if (_mode == TugMode.Shake && _player.CurrentClip != Shake)
        {
            _player.SwapLoop(Shake);
            _player.ReplaceNext([], Loop);
        }
    }

    private void ChangeTo(TugMode next)
    {
        if (next == TugMode.Hang)
        {
            _turning.StartFrom(_rope.Cursor.X);
        }

        _mode = next;
        _isShaking = next == TugMode.Shake;
        _hasPulled = true;
        _framesLeft = next == TugMode.Loop ? _settings.RopeLoopFrames : _settings.RopeModeFrames;
        (string clip, string thenLoop) = next switch
        {
            TugMode.Shake => (Shake, Loop),
            TugMode.Back => (ClipNames.TugBackLoop, ClipNames.TugBackLoop),
            TugMode.Slide => (ClipNames.TugSlideLoop, ClipNames.TugSlideLoop),
            TugMode.Rear => (ClipNames.TugRearStart, ClipNames.TugRearLoop),
            TugMode.Hang => (ClipNames.TugHangLoop, ClipNames.TugHangLoop),
            _ => (Loop, Loop),
        };
        _player.Play(clip, thenLoop);
    }

    private void LetHimOntoTheNextMonitor(IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea)
    {
        int middle = _window.CenterOf(_dog).X;
        Facing? passed = middle < _rope.Home.X ? Facing.Left : middle >= _rope.Home.Right ? Facing.Right : null;
        if (passed is { } side && MonitorBeyond.Edge(_rope.Home, side, everyWorkArea) is { } next)
        {
            _rope.Place(_dog, next, _window);
            _row = (_dog.Y - _rope.Space.StandingTop) / _window.Scale;
        }

        SpaceWithoutTaskbar left = MonitorBeyond.Edge(_rope.Home, Facing.Left, everyWorkArea) ?? _rope.Home;
        SpaceWithoutTaskbar right = MonitorBeyond.Edge(_rope.Home, Facing.Right, everyWorkArea) ?? _rope.Home;
        _farthestLeft = left.X;
        _farthestRight = Math.Max(left.X, right.Right - _window.Width);
    }

    private void CheckWhetherHeLosesIt()
    {
        if (IsInTheAir)
        {
            End = _framesInAir >= _settings.RopeHangFrames ? TugEnd.Lifted : TugEnd.None;
            _framesInAir++;
            return;
        }

        _framesInAir = Math.Max(0, _framesInAir - _settings.RopeRestsPerFrame);
        if (_slid >= _settings.RopeLosesAfter || _pulledAcross > _settings.RopeStretchMost + _settings.RopeSnapsPast)
        {
            End = TugEnd.Slipped;
        }
        else if (_mode != TugMode.Slide)
        {
            _slid = Math.Max(0, _slid - _settings.RopeWinsBackPerFrame);
        }
    }

    private void FeelHardTugs(SpritePoint mouth, double seconds)
    {
        SpritePoint hand = _rope.Hand;
        double before = _handBefore ?? hand.X;
        _handBefore = hand.X;
        if (seconds <= 0)
        {
            return;
        }

        // Only sideways: a quick pull up lifts him.
        double away = Math.Max(0, Math.Abs(hand.X - mouth.X) - Math.Abs(before - mouth.X));
        double kept = Math.Exp(-_settings.RopeTugFeltBy * seconds);
        _tugSpeed = (_tugSpeed * kept) + (away / seconds * (1 - kept));
        if (!IsInTheAir && _rules.PastLength(hand, mouth) > -_settings.RopeTautWithin)
        {
            _slid += away * _rules.ExtraForAHardTug(_tugSpeed);
        }
    }

    private void MoveHim(double seconds)
    {
        if (_clips.RopePointOf(_player.CurrentClip, _player.CurrentFrame) is not { } inFrame)
        {
            return;
        }

        SpritePoint hand = _rope.Hand;
        double before = _x;
        double kept = Math.Exp(-_settings.RopeFollowsBy * seconds);
        double mouthX = _turning.Facing.InFrame(inFrame.X);
        double toHand = hand.X - _x - mouthX;
        double row = 0;
        if (_mode == TugMode.Hang)
        {
            _pulledAcross = 0;
            _x = Approach(_x, hand.X - mouthX, kept, _settings.RopeGive + _settings.RopeStretchMost);
            row = Math.Min(0, hand.Y + _settings.RopeLength - inFrame.Y);
        }
        else
        {
            double pulled = Math.Max(0, Math.Abs(toHand) - ReachAcross(hand.Y - _row - inFrame.Y));
            _x = Approach(_x, _x + (Math.Sign(toHand) * pulled), kept, _settings.RopeStretchMost);
            _x -= _turning.Facing.Sign() * StepsBack(hand, seconds);
            _slid += Math.Min(pulled, Math.Abs(_x - before));
        }

        _x = OnTheMonitors(_x);
        _row = Approach(_row, row, kept, _mode == TugMode.Hang ? _settings.RopeGive + _settings.RopeStretchMost : double.MaxValue);
        if (_mode != TugMode.Hang)
        {
            _pulledAcross = Math.Max(0, Math.Abs(hand.X - _x - mouthX) - ReachAcross(hand.Y - _row - inFrame.Y));
        }

        Coordinates dog = _rope.Space.ToScreen(new SpritePoint(_x, _row));
        if (dog != _dog)
        {
            _dog = dog;
            _rope.MoveWithHim(dog);
            HeMoved?.Invoke(dog);
        }
    }

    private double OnTheMonitors(double x)
    {
        return Math.Clamp(x, _farthestLeft / _window.Scale, _farthestRight / _window.Scale);
    }

    private double ReachAcross(double rowsToHand)
    {
        double reach = _settings.RopeLength + _settings.RopeGive;
        return Math.Max(_settings.RopeLooseAcross, Math.Sqrt(Math.Max(0, (reach * reach) - (rowsToHand * rowsToHand))));
    }

    private static double Approach(double from, double to, double kept, double atMostLeft)
    {
        return to + Math.Clamp((from - to) * kept, -atMostLeft, atMostLeft);
    }

    private double StepsBack(SpritePoint hand, double seconds)
    {
        if (_mode != TugMode.Back || _rope.Mouth is not { } mouth)
        {
            return 0;
        }

        double slack = -_rules.PastLength(hand, mouth);
        double perFrame = slack <= 0 ? 0 : Math.Clamp(slack * _settings.RopeBackShare, _settings.RopeBackSlowest, _settings.RopeBackFastest);
        return perFrame * seconds / _settings.TickInterval.TotalSeconds;
    }

    private void PullTheCursor(SpritePoint mouth, TimeSpan passed)
    {
        SpritePoint hand = _rope.Hand;
        double pull = _clips.PullOf(_player.CurrentClip, _player.CurrentFrame);
        double distance = double.Hypot(mouth.X - hand.X, mouth.Y - hand.Y);
        if (pull <= 0 || distance <= 0 || _rules.PastLength(hand, mouth) <= -_settings.RopeTautWithin)
        {
            return;
        }

        double strength = _rules.Strength(_time.GetElapsedTime(_startedAt));
        double pixels = Math.Min(distance, pull * _settings.RopePull * strength * (passed / _settings.TickInterval)) * _rope.Space.Scale;
        _pullX += (mouth.X - hand.X) / distance * pixels;
        _pullY += (mouth.Y - hand.Y) / distance * pixels;
        Coordinates whole = new((int)_pullX, (int)_pullY);
        _pullX -= whole.X;
        _pullY -= whole.Y;
        Coordinates move = StayOnTheMonitor(whole);
        if (move != new Coordinates(0, 0))
        {
            _mouse.MoveBy(move);
        }
    }

    private Coordinates StayOnTheMonitor(Coordinates move)
    {
        SpaceWithoutTaskbar home = _rope.Home;
        Coordinates from = _rope.Cursor;
        bool isOnIt = from.X >= home.X && from.X < home.Right && from.Y >= home.Y && from.Y < home.Bottom;
        return isOnIt
            ? new Coordinates(Math.Clamp(from.X + move.X, home.X, home.Right - 1), Math.Clamp(from.Y + move.Y, home.Y, home.Bottom - 1)) - from
            : move;
    }
}
