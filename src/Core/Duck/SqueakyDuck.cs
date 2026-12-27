using Core.Animation;
using Core.Chance;
using Core.Interfaces;
using Core.Pet;
using Core.Play;
using Core.Rope;
using Core.Settings;
using Core.Sound;

namespace Core.Duck;

public class SqueakyDuck
{
    private const int KicksPerThrow = 32;
    private const double PictureMiddle = SpriteFacts.DuckPictureSize / 2.0;

    private readonly DuckShape _shape;
    private readonly DuckFlight _flight;
    private readonly Fling _fling;
    private readonly IMouseCursor _mouse;
    private readonly TimeProvider _time;
    private readonly RondaSettings _settings;
    private readonly Random _random;

    private RopeSpace _space = new(0, 1);
    private DuckWalls _walls = new(0, 0, 0, 0);
    private Coordinates _pressedAt = new(0, 0);
    private long _steppedAt;
    private double _notSimulated;
    private double _squash;
    private DuckSide? _squashedBy;
    private bool _isSquashedSideways;
    private int _shakeDirection;
    private double _furthestX;
    private long _shookAt;

    public SqueakyDuck(DuckShape shape, IMouseCursor mouse, TimeProvider time, RondaSettings settings, Random random)
    {
        _shape = shape;
        _flight = new DuckFlight(shape, settings);
        _fling = new Fling(time, settings.DuckFlingMeasuredOver);
        _mouse = mouse;
        _time = time;
        _settings = settings;
        _random = random;
    }

    public event Action? Changed;

    public event Action<DuckSqueak>? Squeaked;

    public event Action? Touched;

    public event Action? TakenFromHim;

    public DuckPlace Place { get; private set; }

    public bool IsPressed { get; private set; }

    public bool IsShown => Place is DuckPlace.Loose or DuckPlace.InYourHand;

    public bool IsInHisMouth => Place == DuckPlace.InHisMouth;

    public bool IsAtRest => Place == DuckPlace.Loose && !IsPressed && _flight.IsAtRest;

    public double X => _flight.X;

    public double Y => _flight.Y;

    public double StopsAtX { get; private set; }

    public Coordinates Center => _space.ToScreen(new SpritePoint(X, Y));

    public DuckLook Look
    {
        get
        {
            int level = (int)Math.Round(_squash * SpriteFacts.DuckSquashLevels);
            int row = level > 0 && _isSquashedSideways ? level + SpriteFacts.DuckSquashLevels : level;
            DuckReach round = _shape.ReachOf(_flight.Angle, _flight.Facing);
            DuckReach squashed = _shape.ReachOf(_flight.Angle, _flight.Facing, row);
            double x = X - PictureMiddle;
            double y = Y - PictureMiddle;
            SpritePoint topLeft = _squashedBy switch
            {
                DuckSide.Floor => new SpritePoint(x, y + round.Down - squashed.Down),
                DuckSide.Ceiling => new SpritePoint(x, y - round.Up + squashed.Up),
                DuckSide.Left => new SpritePoint(x - round.Left + squashed.Left, y),
                DuckSide.Right => new SpritePoint(x + round.Right - squashed.Right, y),
                _ => new SpritePoint(x, y),
            };
            return new DuckLook(_space.ToScreen(topLeft), DuckShape.ColumnAt(_flight.Angle, _flight.Facing), row, _flight.Facing);
        }
    }

    private bool IsMoving => Place == DuckPlace.Loose && !IsPressed && !_flight.IsAtRest;

    public bool CatchesMouse(Coordinates cursor)
    {
        (int x, int y) = cursor - Center;
        return IsShown && (IsPressed || double.Hypot(x, y) <= _settings.DuckClickReach * _space.Scale);
    }

    public bool Holds(DuckWalls walls)
    {
        return X >= walls.Left && X <= walls.Right;
    }

    public void SetRoom(RopeSpace space, DuckWalls walls)
    {
        _space = space;
        _walls = walls;
    }

    public void Throw(SpritePoint from, double angle, Facing facing, double speedX, double speedY)
    {
        Place = DuckPlace.Loose;
        _squash = 0;
        _flight.Put(from.X, from.Y, angle, facing, _walls);
        Launch(speedX, speedY);
    }

    public void Catch(Facing facing)
    {
        Place = DuckPlace.InHisMouth;
        _squash = 0;
        _flight.Put(X, Y, 0, facing, _walls);
        Changed?.Invoke();
    }

    public void CarryAt(SpritePoint mouth, Facing facing)
    {
        _flight.Put(mouth.X, mouth.Y, 0, facing, _walls);
    }

    public void Face(Facing facing)
    {
        _flight.Put(X, Y, 0, facing, _walls);
    }

    public void PutAway()
    {
        Place = DuckPlace.Away;
        IsPressed = false;
        Changed?.Invoke();
    }

    public void Nudge()
    {
        SquashBy(_settings.DuckNudgeSquash, isSideways: true, side: null);
        Changed?.Invoke();
    }

    public void Press(Coordinates cursor)
    {
        if (Place == DuckPlace.Away || IsPressed)
        {
            return;
        }

        IsPressed = true;
        _pressedAt = cursor;
        _steppedAt = _time.GetTimestamp();
        SquashBy(1, isSideways: false, _flight.IsAtRest ? DuckSide.Floor : null);
        Squeaked?.Invoke(new DuckSqueak(SoundNames.DuckSqueeze));
        Touched?.Invoke();
        Changed?.Invoke();
    }

    public void Release()
    {
        if (!IsPressed)
        {
            return;
        }

        FollowYourHand();
        IsPressed = false;
        if (Place == DuckPlace.InYourHand)
        {
            Place = DuckPlace.Loose;
            Fling();
            return;
        }

        Squeaked?.Invoke(new DuckSqueak(SoundNames.DuckLetGo, _settings.DuckLetGoLoudness));
        if (IsMoving)
        {
            Launch(0, 0);
        }

        Changed?.Invoke();
    }

    public bool Follow()
    {
        long now = _time.GetTimestamp();
        double seconds = Math.Min(_time.GetElapsedTime(_steppedAt, now).TotalSeconds, _settings.DuckLongestFrame.TotalSeconds);
        _steppedAt = now;
        if (!IsPressed || Place == DuckPlace.InYourHand)
        {
            _squash = Math.Max(0, _squash - (_settings.DuckSquashFades * seconds));
        }

        if (IsPressed)
        {
            FollowYourHand();
        }
        else if (IsMoving)
        {
            Fly(seconds);
        }

        return IsPressed || IsMoving || (IsShown && _squash > 0);
    }

    private void Fly(double seconds)
    {
        _notSimulated += seconds * _settings.DuckStepsPerSecond;
        for (; _notSimulated >= 1 && !_flight.IsAtRest; _notSimulated--)
        {
            _flight.Step(_walls, Hit);
        }
    }

    private void Hit(DuckHit hit)
    {
        double hard = Math.Clamp(hit.Speed / _settings.DuckLoudestAt, 0, 1);
        string sound = hit.Speed > _settings.DuckLongSqueakFrom ? SoundNames.DuckSqueakLong
            : hit.Speed > _settings.DuckSmallSqueakUpTo ? SoundNames.DuckSqueak
            : SoundNames.DuckSqueakSmall;
        double pitch = (_settings.DuckPitchSoft - (_settings.DuckPitchDrop * hard)) * _random.Between(_settings.DuckPitchMin, _settings.DuckPitchMax);
        SquashBy(Math.Max(hard, _settings.DuckSquashLeast), hit.Side is DuckSide.Left or DuckSide.Right, hit.Side);
        Squeaked?.Invoke(new DuckSqueak(sound, Math.Max(hard, _settings.DuckQuietest), pitch));
    }

    private void FollowYourHand()
    {
        if (_mouse.GetPosition() is not { } cursor)
        {
            return;
        }

        if (Place != DuckPlace.InYourHand)
        {
            (int x, int y) = cursor - _pressedAt;
            if (double.Hypot(x, y) <= _settings.DuckDragStart * _space.Scale)
            {
                return;
            }

            TakeInHand(cursor);
        }

        SpritePoint hand = _space.ToSprite(cursor);
        _flight.Put(hand.X, hand.Y, _flight.Angle, _flight.Facing, _walls);
        _fling.Add(cursor);
        SqueakWhenShaken(hand.X);
    }

    private void TakeInHand(Coordinates cursor)
    {
        bool wasInHisMouth = IsInHisMouth;
        Place = DuckPlace.InYourHand;
        _squashedBy = null;
        _fling.Start(cursor);
        _shakeDirection = 0;
        _furthestX = _space.ToSprite(cursor).X;
        if (wasInHisMouth)
        {
            TakenFromHim?.Invoke();
        }

        Changed?.Invoke();
    }

    private void SqueakWhenShaken(double x)
    {
        if (_shakeDirection == 0)
        {
            _shakeDirection = Math.Sign(x - _furthestX);
        }

        _furthestX = _shakeDirection < 0 ? Math.Min(_furthestX, x) : Math.Max(_furthestX, x);
        if (Math.Abs(x - _furthestX) <= _settings.DuckShakeTurn)
        {
            return;
        }

        _shakeDirection = -_shakeDirection;
        _furthestX = x;
        if (_time.GetElapsedTime(_shookAt) < _settings.DuckShakeEvery)
        {
            return;
        }

        _shookAt = _time.GetTimestamp();
        SquashBy(_settings.DuckShakeSquash, isSideways: true, side: null);
        Squeaked?.Invoke(new DuckSqueak(SoundNames.DuckSqueak, _settings.DuckShakeLoudness));
        Touched?.Invoke();
    }

    private void Fling()
    {
        (double x, double y) = _fling.SpeedPerSecond();
        double speed = double.Hypot(x, y) / _space.Scale;
        double kept = (speed > _settings.DuckMaxFlingSpeed ? _settings.DuckMaxFlingSpeed / speed : 1) / _space.Scale;
        Launch(x * kept, y * kept);
    }

    private void Launch(double speedX, double speedY)
    {
        List<DuckKick> kicks = [];
        for (int each = 0; each < KicksPerThrow; each++)
        {
            kicks.Add(new DuckKick(AnyWay(_settings.DuckBounceVaries), AnyWay(_settings.DuckKickSideways), AnyWay(_settings.DuckKickSpin)));
        }

        _flight.Launch(speedX, speedY, speedX * _settings.DuckFlingSpin, kicks);
        StopsAtX = _flight.WhereItStops(_walls);
        _notSimulated = 0;
        _steppedAt = _time.GetTimestamp();
        Changed?.Invoke();
    }

    private double AnyWay(double most)
    {
        return _random.Between(-most, most);
    }

    private void SquashBy(double squash, bool isSideways, DuckSide? side)
    {
        _squash = squash;
        _isSquashedSideways = isSideways;
        _squashedBy = side;
    }
}
