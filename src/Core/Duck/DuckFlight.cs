using Core.Pet;
using Core.Settings;

namespace Core.Duck;

public sealed class DuckFlight(DuckShape shape, RondaSettings settings)
{
    private double _speedX;
    private double _speedY;
    private double _spin;
    private bool _isRolling;
    private IReadOnlyList<DuckKick> _kicks = [new DuckKick(0, 0, 0)];
    private int _bounces;

    public double X { get; private set; }

    public double Y { get; private set; }

    public double Angle { get; private set; }

    public Facing Facing { get; private set; }

    public bool IsAtRest { get; private set; }

    public void Put(double x, double y, double angle, Facing facing, DuckWalls walls)
    {
        Angle = angle;
        Facing = facing;
        DuckReach reach = shape.ReachOf(angle, facing);
        X = Math.Clamp(x, walls.Left + reach.Left, Math.Max(walls.Left + reach.Left, walls.Right - reach.Right));
        Y = Math.Clamp(y, walls.Ceiling + reach.Up, walls.Floor - reach.Down);
    }

    public void Launch(double speedX, double speedY, double spin, IReadOnlyList<DuckKick> kicks)
    {
        _speedX = speedX;
        _speedY = speedY;
        _spin = spin;
        _kicks = kicks;
        _bounces = 0;
        _isRolling = false;
        IsAtRest = false;
    }

    public double WhereItStops(DuckWalls walls)
    {
        DuckFlight flight = (DuckFlight)MemberwiseClone();
        double steps = settings.DuckForeseenFor.TotalSeconds * settings.DuckStepsPerSecond;
        for (int step = 0; step < steps && !flight.IsAtRest; step++)
        {
            flight.Step(walls);
        }

        return flight.X;
    }

    public void Step(DuckWalls walls, Action<DuckHit>? onHit = null)
    {
        if (IsAtRest)
        {
            return;
        }

        double seconds = 1.0 / settings.DuckStepsPerSecond;
        if (_isRolling)
        {
            Roll(walls, seconds);
        }
        else
        {
            Fly(walls, seconds, onHit);
        }

        HitTheSides(walls, onHit);
    }

    private void Fly(DuckWalls walls, double seconds, Action<DuckHit>? onHit)
    {
        DuckReach reach = shape.ReachOf(Angle, Facing);
        _speedY += (settings.Gravity - (settings.DuckAirDrag * _speedY * Math.Abs(_speedY))) * seconds;
        X += _speedX * seconds;
        Y += _speedY * seconds;
        Angle += _spin * seconds;
        if (Y + reach.Down >= walls.Floor && _speedY > 0)
        {
            Y = walls.Floor - reach.Down;
            onHit?.Invoke(new DuckHit(DuckSide.Floor, _speedY));
            BounceOffTheFloor();
        }

        if (Y - reach.Up <= walls.Ceiling && _speedY < 0)
        {
            Y = walls.Ceiling + reach.Up;
            onHit?.Invoke(new DuckHit(DuckSide.Ceiling, -_speedY));
            _speedY *= -settings.DuckCeilingBounce;
            _spin *= -settings.DuckCeilingSpin;
        }
    }

    private void BounceOffTheFloor()
    {
        DuckKick kick = _kicks[_bounces++ % _kicks.Count];
        double landed = _speedY;
        _speedY = -landed * (settings.DuckBounce + kick.Bounce);
        _speedX = (_speedX * settings.DuckFloorKeeps) + (kick.Sideways * landed);
        _spin = (_speedX * settings.DuckSpin) + (kick.Spin * landed);
        if (-_speedY < settings.DuckStopsBouncingBelow)
        {
            _speedY = 0;
            _isRolling = true;
            _spin *= settings.DuckRollKeepsSpin;
        }
    }

    private void Roll(DuckWalls walls, double seconds)
    {
        double inward = InwardFromTheEdge(walls);
        if (inward != 0)
        {
            _speedX = inward * Math.Max(settings.DuckRollsInwardAt, inward * _speedX);
        }
        else
        {
            double slower = Math.Abs(_speedX) - (settings.DuckRollSlowsBy * seconds);
            _speedX = Math.Sign(_speedX) * Math.Max(0, slower);
        }

        X += _speedX * seconds;
        double upright = 360 * Math.Round(Angle / 360);
        double off = Angle - upright;
        _spin += ((-off * settings.DuckRightsItself) - (_spin * settings.DuckRightingDrag)) * seconds;
        Angle += _spin * seconds;
        if (inward == 0 && _speedX == 0 && Math.Abs(off) < settings.DuckRestsWithinAngle && Math.Abs(_spin) < settings.DuckRestsBelowSpin)
        {
            IsAtRest = true;
            Angle = upright;
        }

        Y = walls.Floor - shape.ReachOf(Angle, Facing).Down;
    }

    private int InwardFromTheEdge(DuckWalls walls)
    {
        return X < walls.Left + settings.DuckEdgeMargin ? 1 : X > walls.Right - settings.DuckEdgeMargin ? -1 : 0;
    }

    private void HitTheSides(DuckWalls walls, Action<DuckHit>? onHit)
    {
        DuckReach reach = shape.ReachOf(Angle, Facing);
        if (X - reach.Left <= walls.Left && _speedX < 0)
        {
            X = walls.Left + reach.Left;
            BounceOffASide(DuckSide.Left, 1, onHit);
        }
        else if (X + reach.Right >= walls.Right && _speedX > 0)
        {
            X = walls.Right - reach.Right;
            BounceOffASide(DuckSide.Right, -1, onHit);
        }
    }

    private void BounceOffASide(DuckSide side, int inward, Action<DuckHit>? onHit)
    {
        double speed = Math.Abs(_speedX);
        onHit?.Invoke(new DuckHit(side, speed));
        _speedX = inward * Math.Max(settings.DuckWallSlowest, speed * settings.DuckWallBounce);
        _spin = (-_spin * settings.DuckWallSpin) + (inward * _speedY * settings.DuckWallSpinFromFall);
    }
}
