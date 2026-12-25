using Core.Animation;

namespace Core.Rope;

public class RopeLine(double length)
{
    private const int PointCount = 10;
    private const int Rounds = 14;
    private const int StepsPerSecond = 240;
    private const double Gravity = 1500;
    private const double SpeedKept = 0.992;
    private const double FloorRow = 89;
    private const double GripOnFloor = 0.55;
    private const double Nudge = 0.3;
    private const double WallBounce = 0.5;
    private const double HalfThickness = 3;
    private const double LongestFrame = 0.1;

    private readonly double[] _x = new double[PointCount];
    private readonly double[] _y = new double[PointCount];
    private readonly double[] _lastX = new double[PointCount];
    private readonly double[] _lastY = new double[PointCount];
    private double _behind;
    private bool _isFlying;
    private int _mouthAt;

    public IReadOnlyList<SpritePoint> Points => [.. Enumerable.Range(0, PointCount).Select(each => new SpritePoint(_x[each], _y[each]))];

    public double MiddleX => _x.Average();

    public double MiddleRow => _y.Average();

    public bool TouchesFloor => _y.Any(row => row >= FloorRow);

    public RopeWalls? Walls { get; set; }

    public bool IsHeldByTheMiddle => _mouthAt > 0;

    public void HangByTheMiddle(SpritePoint mouth)
    {
        _mouthAt = PointCount / 2;
        for (int each = 0; each < PointCount; each++)
        {
            int fromMouth = each - _mouthAt;
            _x[each] = _lastX[each] = mouth.X + fromMouth;
            _y[each] = _lastY[each] = mouth.Y + (Math.Abs(fromMouth) * length / (PointCount - 1));
        }

        _behind = 0;
    }

    public void Lay(SpritePoint mouth, SpritePoint hand)
    {
        _mouthAt = 0;
        _isFlying = false;
        for (int each = 0; each < PointCount; each++)
        {
            double share = each / (PointCount - 1.0);
            _x[each] = _lastX[each] = mouth.X + ((hand.X - mouth.X) * share);
            _y[each] = _lastY[each] = mouth.Y + ((hand.Y - mouth.Y) * share);
        }

        _behind = 0;
    }

    public void Throw(double fromX, double across, double height)
    {
        Lay(new SpritePoint(fromX - (length / 2), FloorRow), new SpritePoint(fromX + (length / 2), FloorRow));
        Loosen();
        double upSpeed = Math.Sqrt(2 * Gravity * height);
        double flight = 2 * upSpeed / Gravity;
        for (int each = 0; each < PointCount; each++)
        {
            _lastX[each] = _x[each] - (across / flight / StepsPerSecond);
            _lastY[each] = _y[each] + (upSpeed / StepsPerSecond);
        }

        _isFlying = true;
    }

    public void MoveRows(double rows)
    {
        for (int each = 0; each < PointCount; each++)
        {
            _y[each] += rows;
            _lastY[each] += rows;
        }
    }

    public void Loosen()
    {
        // A rope that hangs dead straight would land standing on its end.
        for (int each = 0; each < PointCount; each++)
        {
            _x[each] += each % 2 == 0 ? Nudge : -Nudge;
        }
    }

    public void Advance(TimeSpan passed, SpritePoint? mouth, SpritePoint? hand)
    {
        _behind = Math.Min(_behind + passed.TotalSeconds, LongestFrame);
        while (_behind >= 1.0 / StepsPerSecond)
        {
            _behind -= 1.0 / StepsPerSecond;
            Step(mouth, hand);
        }

        Pin(mouth, hand);
    }

    private void Step(SpritePoint? mouth, SpritePoint? hand)
    {
        double kept = _isFlying ? 1 : SpeedKept;
        for (int each = 0; each < PointCount; each++)
        {
            double speedX = (_x[each] - _lastX[each]) * kept;
            double speedY = (_y[each] - _lastY[each]) * kept;
            _lastX[each] = _x[each];
            _lastY[each] = _y[each];
            _x[each] += speedX;
            _y[each] += speedY + (Gravity / StepsPerSecond / StepsPerSecond);
        }

        for (int round = 0; round < Rounds; round++)
        {
            Pin(mouth, hand);
            KeepLength();
            KeepAboveFloor();
            KeepInsideWalls();
        }
    }

    private void KeepLength()
    {
        double wanted = length / (PointCount - 1);
        for (int each = 0; each < PointCount - 1; each++)
        {
            double x = _x[each + 1] - _x[each];
            double y = _y[each + 1] - _y[each];
            double distance = Math.Max(double.Hypot(x, y), 0.01);
            double share = (distance - wanted) / distance / 2;
            _x[each] += x * share;
            _y[each] += y * share;
            _x[each + 1] -= x * share;
            _y[each + 1] -= y * share;
        }
    }

    private void KeepAboveFloor()
    {
        for (int each = 0; each < PointCount; each++)
        {
            if (_y[each] > FloorRow)
            {
                _y[each] = FloorRow;
                _isFlying = false;
                _lastX[each] = _x[each] - ((_x[each] - _lastX[each]) * GripOnFloor);
            }
        }
    }

    private void KeepInsideWalls()
    {
        if (Walls is null)
        {
            return;
        }

        for (int each = 0; each < PointCount; each++)
        {
            Bounce(ref _x[each], ref _lastX[each], Walls.Left + HalfThickness, Walls.Right - HalfThickness);
            Bounce(ref _y[each], ref _lastY[each], Walls.Top + HalfThickness, double.PositiveInfinity);
        }
    }

    private static void Bounce(ref double at, ref double last, double least, double most)
    {
        double inside = Math.Max(least, Math.Min(most, at));
        if (inside == at)
        {
            return;
        }

        double speed = at - last;
        bool goesOut = Math.Sign(speed) == Math.Sign(at - inside);
        at = inside;
        last = inside - (goesOut ? -speed * WallBounce : speed);
    }

    private void Pin(SpritePoint? mouth, SpritePoint? hand)
    {
        if (mouth is not null)
        {
            (_x[_mouthAt], _y[_mouthAt]) = (mouth.X, mouth.Y);
        }

        if (hand is not null)
        {
            (_x[PointCount - 1], _y[PointCount - 1]) = (hand.X, hand.Y);
        }
    }
}
