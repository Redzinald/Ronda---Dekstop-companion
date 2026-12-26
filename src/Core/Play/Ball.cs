using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Core.Play;

public class Ball(TimeProvider time, RondaSettings settings)
{
    private readonly Fling _fling = new(time, settings.BallFlingMeasuredOver);
    private readonly BallFlight _flight = new(settings);
    private long _lastStep;
    private long _grabbedAt;
    private TimeSpan _notSimulated;
    private Coordinates _grabOffset = new(0, 0);

    public event Action? Placed;

    public event Action? Launched;

    public event Action<double>? Landed;

    public event Action? Carried;

    public event Action? Gone;

    public bool IsOut { get; private set; }

    public bool IsMoving => _flight.IsMoving;

    public bool IsHeld { get; private set; }

    public bool IsWithRonda { get; private set; }

    public int Throws { get; private set; }

    public int Grabs { get; private set; }

    public TimeSpan HeldFor => IsHeld ? time.GetElapsedTime(_grabbedAt) : TimeSpan.Zero;

    public Coordinates Position => new((int)Math.Round(_flight.X), (int)Math.Round(_flight.Y));

    public Coordinates Center => new((int)Math.Round(_flight.Center.X), (int)Math.Round(_flight.Center.Y));

    public int RollPicture
    {
        get
        {
            int turned = (int)Math.Round(_flight.Rolled / settings.BallRollsPicturePer) % SpriteFacts.BallRollPictures;
            return turned < 0 ? turned + SpriteFacts.BallRollPictures : turned;
        }
    }

    public void Throw(Coordinates from, Facing toward, SpaceWithoutTaskbar workArea, double scale)
    {
        Place(from, workArea, scale);
        double upSpeed = Math.Sqrt(2 * _flight.Gravity * settings.BallThrowHeight * scale);
        double flight = 2 * upSpeed / _flight.Gravity;
        ThrowWith(settings.BallThrowDistance * scale / flight * toward.Sign(), -upSpeed);
    }

    public void ThrowTo(Coordinates from, BallPoint target, TimeSpan flight, SpaceWithoutTaskbar workArea, double scale)
    {
        Place(from, workArea, scale);
        double step = settings.BallSimulationStep.TotalSeconds;
        double steps = Math.Round(flight / settings.BallSimulationStep);
        double seconds = steps * step;
        double fallen = _flight.Gravity * step * step * steps * (steps + 1) / 2;
        BallPoint start = _flight.Center;
        ThrowWith((target.X - start.X) / seconds, (target.Y - start.Y - fallen) / seconds);
    }

    public IReadOnlyList<BallPoint> Predict(IReadOnlyCollection<SpaceWithoutTaskbar> workAreas, TimeSpan every, int count)
    {
        BallFlight flight = _flight.Copy();
        TimeSpan behind = _notSimulated + (IsMoving ? time.GetElapsedTime(_lastStep) : TimeSpan.Zero);
        TimeSpan simulated = TimeSpan.Zero;
        List<BallPoint> path = new(count);
        for (int i = 0; i < count; i++)
        {
            TimeSpan due = behind + (every * i);
            while (flight.IsMoving && simulated + settings.BallSimulationStep <= due)
            {
                flight.Simulate(settings.BallSimulationStep.TotalSeconds, workAreas);
                simulated += settings.BallSimulationStep;
            }

            path.Add(flight.Center);
        }

        return path;
    }

    public bool CatchesMouse(Coordinates cursor)
    {
        Coordinates ball = Position;
        int size = (int)Math.Round(_flight.Size);
        return IsHeld || (IsOut && cursor.X >= ball.X && cursor.X < ball.X + size && cursor.Y >= ball.Y && cursor.Y < ball.Y + size);
    }

    public void Grab(Coordinates cursor)
    {
        if (!IsOut)
        {
            return;
        }

        IsHeld = true;
        Grabs++;
        _grabbedAt = time.GetTimestamp();
        IsWithRonda = false;
        _flight.Stop();
        _grabOffset = cursor - Position;
        _fling.Start(Position);
    }

    public Coordinates Hold(Coordinates cursor, SpaceWithoutTaskbar workArea)
    {
        _flight.WorkArea = workArea;
        Coordinates wanted = cursor - _grabOffset;
        _flight.X = Math.Clamp(wanted.X, workArea.X, _flight.RightWall);
        _flight.Y = Math.Clamp(wanted.Y, workArea.Y, _flight.Floor);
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
        double fastest = settings.BallMaxFlingSpeed * _flight.Scale;
        double kept = speed > fastest ? fastest / speed : 1;
        IsHeld = false;
        ThrowWith(speedX * kept, speedY * kept);
    }

    public void CarryAt(BallPoint center, SpaceWithoutTaskbar workArea)
    {
        if (!IsOut || IsHeld)
        {
            return;
        }

        IsWithRonda = true;
        _flight.Stop();
        _flight.WorkArea = workArea;
        _flight.X = center.X - (_flight.Size / 2);
        _flight.Y = center.Y - (_flight.Size / 2);
        Carried?.Invoke();
    }

    public void LetGo()
    {
        IsWithRonda = false;
    }

    public void Drop()
    {
        if (!IsWithRonda)
        {
            return;
        }

        IsWithRonda = false;
        Launch(0, 0);
    }

    public void PutAway()
    {
        if (!IsOut)
        {
            return;
        }

        _flight.Stop();
        IsOut = false;
        IsHeld = false;
        IsWithRonda = false;
        Gone?.Invoke();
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
            if (_flight.Simulate(settings.BallSimulationStep.TotalSeconds, workAreas) is { } landingSpeed)
            {
                Landed?.Invoke(landingSpeed);
            }
        }

        return Position;
    }

    private void Place(Coordinates from, SpaceWithoutTaskbar workArea, double scale)
    {
        _flight.WorkArea = workArea;
        _flight.Scale = scale;
        _flight.X = Math.Clamp(from.X, workArea.X, _flight.RightWall);
        _flight.Y = Math.Min(from.Y, _flight.Floor);
        IsHeld = false;
        IsWithRonda = false;
        IsOut = true;
        Placed?.Invoke();
    }

    private void ThrowWith(double speedX, double speedY)
    {
        Throws++;
        Launch(speedX, speedY);
    }

    private void Launch(double speedX, double speedY)
    {
        _flight.Launch(speedX, speedY);
        _notSimulated = TimeSpan.Zero;
        _lastStep = time.GetTimestamp();
        Launched?.Invoke();
    }
}
