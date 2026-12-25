using Core.Animation;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Core.Play;

internal sealed class BallFlight(RondaSettings settings)
{
    private double _speedX;
    private double _speedY;
    private bool _rolling;

    public SpaceWithoutTaskbar WorkArea { get; set; } = new(0, 0, 0, 0);

    public double Scale { get; set; }

    public double X { get; set; }

    public double Y { get; set; }

    public bool IsMoving { get; private set; }

    public double Rolled { get; private set; }

    public double Size => SpriteFacts.BallSize * Scale;

    public double Floor => WorkArea.Bottom - Size;

    public double RightWall => WorkArea.Right - Size;

    public double Gravity => settings.Gravity * Scale;

    public BallPoint Center => new(X + (Size / 2), Y + (Size / 2));

    public void Launch(double speedX, double speedY)
    {
        _speedX = speedX;
        _speedY = speedY;
        _rolling = false;
        IsMoving = true;
    }

    public void Stop()
    {
        _speedX = 0;
        _speedY = 0;
        _rolling = false;
        IsMoving = false;
    }

    public BallFlight Copy()
    {
        return (BallFlight)MemberwiseClone();
    }

    public double? Simulate(double seconds, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas)
    {
        double before = X;
        double? landingSpeed = Move(seconds, workAreas);
        Rolled += (X - before) / Scale;
        return landingSpeed;
    }

    private double? Move(double seconds, IReadOnlyCollection<SpaceWithoutTaskbar> workAreas)
    {
        double? landingSpeed = null;
        if (_rolling)
        {
            Roll(seconds);
        }
        else
        {
            landingSpeed = Fly(seconds);
        }

        if (Y < WorkArea.Y && _speedY < 0)
        {
            Y = WorkArea.Y;
            _speedY = -_speedY * settings.BallWallBounce;
        }

        Facing? edge = (X < WorkArea.X && _speedX < 0) ? Facing.Left : (X > RightWall && _speedX > 0) ? Facing.Right : null;
        if (edge is null)
        {
            return landingSpeed;
        }

        if (MonitorBeyond.Edge(WorkArea, edge.Value, workAreas, Y, Y + Size) is { } next)
        {
            WorkArea = next;
            _rolling = _rolling && Y >= Floor;
            return landingSpeed;
        }

        X = Math.Clamp(X, WorkArea.X, RightWall);
        _speedX = -_speedX * settings.BallWallBounce;
        return landingSpeed;
    }

    private double? Fly(double seconds)
    {
        _speedY += Gravity * seconds;
        X += _speedX * seconds;
        Y += _speedY * seconds;
        if (Y < Floor)
        {
            return null;
        }

        double landingSpeed = _speedY / Scale;
        Y = Floor;
        _speedX *= settings.BallSpeedKeptOnBounce;
        double bounce = _speedY * settings.BallBounce;
        _rolling = bounce < settings.BallRollsBelowSpeed * Scale;
        _speedY = _rolling ? 0 : -bounce;
        return landingSpeed;
    }

    private void Roll(double seconds)
    {
        double speed = Math.Max(Math.Abs(_speedX) - (settings.BallRollFriction * Scale * seconds), 0);
        _speedX = Math.CopySign(speed, _speedX);
        X += _speedX * seconds;
        IsMoving = speed > 0;
    }
}
