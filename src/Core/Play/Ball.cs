using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Core.Play;

public class Ball(TimeProvider time, RondaSettings settings)
{
    private readonly Fling _fling = new(time, settings);
    private SpaceWithoutTaskbar _workArea = new(0, 0, 0, 0);
    private double _scale;
    private double _x;
    private double _y;
    private double _speedX;
    private double _speedY;
    private bool _rolling;
    private long _lastStep;
    private TimeSpan _notSimulated;
    private Coordinates _grabOffset = new(0, 0);

    public event Action? Thrown;

    public bool IsOut { get; private set; }

    public bool IsMoving { get; private set; }

    public bool IsHeld { get; private set; }

    public Coordinates Position => new((int)Math.Round(_x), (int)Math.Round(_y));

    public Coordinates Center => new((int)Math.Round(_x + (Size / 2)), (int)Math.Round(_y + (Size / 2)));

    private double Size => SpriteFacts.BallSize * _scale;

    private double Floor => _workArea.Bottom - Size;

    private double RightWall => _workArea.Right - Size;

    private double Gravity => settings.Gravity * _scale;

    public void Throw(Coordinates from, Facing toward, SpaceWithoutTaskbar workArea, double scale)
    {
        _workArea = workArea;
        _scale = scale;
        _x = Math.Clamp(from.X, workArea.X, RightWall);
        _y = Math.Min(from.Y, Floor);

        double upSpeed = Math.Sqrt(2 * Gravity * settings.BallThrowHeight * scale);
        double flight = 2 * upSpeed / Gravity;
        Launch(settings.BallThrowDistance * scale / flight * (toward == Facing.Left ? -1 : 1), -upSpeed);
        IsHeld = false;
        IsOut = true;
        Thrown?.Invoke();
    }

    public bool CatchesMouse(Coordinates cursor)
    {
        Coordinates ball = Position;
        int size = (int)Math.Round(Size);
        return IsHeld || (IsOut && cursor.X >= ball.X && cursor.X < ball.X + size && cursor.Y >= ball.Y && cursor.Y < ball.Y + size);
    }

    public void Grab(Coordinates cursor)
    {
        if (!IsOut)
        {
            return;
        }

        IsHeld = true;
        IsMoving = false;
        _grabOffset = cursor - Position;
        _fling.Start(Position);
    }

    public Coordinates Hold(Coordinates cursor, SpaceWithoutTaskbar workArea)
    {
        _workArea = workArea;
        Coordinates wanted = cursor - _grabOffset;
        _x = Math.Clamp(wanted.X, workArea.X, RightWall);
        _y = Math.Clamp(wanted.Y, workArea.Y, Floor);
        _fling.Add(Position);
        return Position;
    }

    public void Release()
    {
        if (!IsHeld)
        {
            return;
        }

        _fling.Add(Position);
        (double speedX, double speedY) = _fling.SpeedPerSecond();
        double speed = Math.Sqrt((speedX * speedX) + (speedY * speedY));
        double fastest = settings.BallMaxFlingSpeed * _scale;
        double kept = speed > fastest ? fastest / speed : 1;
        Launch(speedX * kept, speedY * kept);
        IsHeld = false;
    }

    public Coordinates Step(IReadOnlyCollection<SpaceWithoutTaskbar> workAreas)
    {
        long now = time.GetTimestamp();
        TimeSpan sinceLastStep = time.GetElapsedTime(_lastStep, now);
        _lastStep = now;
        if (!IsMoving)
        {
            return Position;
        }

        _notSimulated += sinceLastStep < settings.BallLongestFrame ? sinceLastStep : settings.BallLongestFrame;
        while (IsMoving && _notSimulated >= settings.BallSimulationStep)
        {
            _notSimulated -= settings.BallSimulationStep;
            Simulate(settings.BallSimulationStep.TotalSeconds, workAreas);
        }

        return Position;
    }

    private void Launch(double speedX, double speedY)
    {
        _speedX = speedX;
        _speedY = speedY;
        _rolling = false;
        _notSimulated = TimeSpan.Zero;
        _lastStep = time.GetTimestamp();
        IsMoving = true;
    }

    private void Simulate(double seconds, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas)
    {
        if (_rolling)
        {
            Roll(seconds);
        }
        else
        {
            Fly(seconds);
        }

        if (_y < _workArea.Y && _speedY < 0)
        {
            _y = _workArea.Y;
            _speedY = -_speedY * settings.BallWallBounce;
        }

        Facing? edge = (_x < _workArea.X && _speedX < 0) ? Facing.Left : (_x > RightWall && _speedX > 0) ? Facing.Right : null;
        if (edge is null)
        {
            return;
        }

        if (MonitorBeyond.Edge(_workArea, edge.Value, workAreas, _y, _y + Size) is { } next)
        {
            _workArea = next;
            _rolling = _rolling && _y >= Floor;
            return;
        }

        _x = Math.Clamp(_x, _workArea.X, RightWall);
        _speedX = -_speedX * settings.BallWallBounce;
    }

    private void Fly(double seconds)
    {
        _speedY += Gravity * seconds;
        _x += _speedX * seconds;
        _y += _speedY * seconds;
        if (_y < Floor)
        {
            return;
        }

        _y = Floor;
        _speedX *= settings.BallSpeedKeptOnBounce;
        double bounce = _speedY * settings.BallBounce;
        _rolling = bounce < settings.BallRollsBelowSpeed * _scale;
        _speedY = _rolling ? 0 : -bounce;
    }

    private void Roll(double seconds)
    {
        double speed = Math.Max(Math.Abs(_speedX) - (settings.BallRollFriction * _scale * seconds), 0);
        _speedX = Math.CopySign(speed, _speedX);
        _x += _speedX * seconds;
        IsMoving = speed > 0;
    }
}
