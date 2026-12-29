using Core.Chance;
using Core.Settings;
using Core.Sound;

namespace Core.NoGravity;

public class Flight(FloatingBody body, FloatClipCatalog clips, FloatEffects effects, RondaSettings settings, Random random)
{
    private const double FastSpin = 3.4;
    private const double CalmSpin = 2.4;
    private const double SpinSlowsFrom = 3;
    private const double FastSpinDrag = 0.5;
    private const double SpinDrag = 0.12;
    private const double SwimSpeedUnder = 75;
    private const double SwimSpinUnder = 1.6;
    private const double TiltedFrom = 0.3;
    private const double SideOfTheRoom = 0.3;
    private const double UprightPull = 5;
    private const double UprightDrag = 3.4;
    private const double SwimShortest = 0.9;
    private const double UprightWithin = 0.08;
    private const double UprightSpinUnder = 0.25;
    private const double SwimSpeedsUp = 0.9;
    private const double SwimRises = 0.8;
    private const double PaddlingSlows = 0.5;
    private const double PaddleStarts = 0.22;
    private const double PaddleEnds = 0.25;
    private const double PaddleLoopsPerSecond = 1.45;
    private const int PaddleFrames = 12;
    private const double IdlePull = 0.5;
    private const double IdleDrag = 0.7;
    private const double IdleSway = 0.1;
    private const double IdleSwayTime = 1.3;
    private const double MixTime = 0.22;
    private const double FlyMixFrom = 0.7;
    private const double MidMixFrom = 0.15;
    private const double FloatLoopsPerSecond = 0.25;
    private const double FlyIsFasterBy = 0.85;
    private const int FlyFrames = 8;
    private const int FloatFrames = 16;
    private const int BlinkFrame = 4;
    private const double BlinkPart = 0.5;
    private const double TooLateToTurn = 0.1;
    private const double TurnsAtMost = 1.9;
    private const double TurnSpinMost = 6;
    private const double TurnsBy = 0.14;
    private const double SoftBounce = 1.8;
    private const double SoftKeepsSpin = 0.6;
    private const double SoftHeardFrom = 14;

    private readonly Bouncing _bouncing = new(body, clips, effects, settings, random);
    private Swim? _swim;
    private bool _looksFast;
    private double _mix;
    private double _phase;
    private double _slowFor;
    private double _swimsIn = settings.NoGravityRestsMax.TotalSeconds;
    private double _clock;
    private bool _seesItComing = true;

    public WallBounce? Bounce { get; private set; }

    public void Start(bool looksFast = false)
    {
        Bounce = null;
        _swim = null;
        _looksFast = looksFast;
        _mix = 0;
        _slowFor = 0;
        LookOut();
    }

    public void Stop()
    {
        if (Bounce is { HasHit: true, HasLeft: false } bounce)
        {
            body.SpeedX = bounce.LeaveSpeedX * settings.NoGravityKeepsWhenOff;
            body.Spin = 0;
        }

        Bounce = null;
        _swim = null;
    }

    public void Step(double seconds)
    {
        _clock += seconds;
        if (Bounce is null)
        {
            Float(seconds);
        }
        else
        {
            GoOnBouncing(Bounce, seconds);
        }
    }

    private void GoOnBouncing(WallBounce bounce, double seconds)
    {
        if (_bouncing.Step(bounce, seconds, Drift))
        {
            return;
        }

        Bounce = null;
        _phase = 0;
        _looksFast = bounce.Part == BodyPart.Paws;
        _mix = 0;
        LookOut();
        Float(0);
    }

    private void LookOut()
    {
        _seesItComing = random.NextDouble() < settings.NoGravitySeesItComing;
    }

    private void Drift(double seconds)
    {
        double keeps = Math.Exp(-seconds * settings.NoGravityAirDrag);
        body.SpeedX *= keeps;
        body.SpeedY *= keeps;
        body.Spin *= Math.Exp(-seconds * (Math.Abs(body.Spin) > SpinSlowsFrom ? FastSpinDrag : SpinDrag));
        body.Move(seconds);
        body.Angle += body.Spin * seconds;
    }

    private void Float(double seconds)
    {
        Drift(seconds);
        double speed = body.Speed;
        double spin = Math.Abs(body.Spin);
        _slowFor = speed < SwimSpeedUnder && spin < SwimSpinUnder ? _slowFor + seconds : 0;
        bool isCalm = _slowFor > settings.NoGravitySwimAfter.TotalSeconds;
        if (_swim is null && isCalm)
        {
            SwimIfDue(seconds);
        }

        if (_swim is not null)
        {
            if (Paddle(_swim, seconds))
            {
                return;
            }
        }
        else if (isCalm)
        {
            body.Spin += (((-Angles.Wrap(body.Angle) * IdlePull) - (body.Spin * IdleDrag)) * seconds) + (Math.Sin(_clock / IdleSwayTime) * IdleSway * seconds);
        }

        if (speed > settings.NoGravityFlyFrom || spin > FastSpin)
        {
            _looksFast = true;
        }
        else if (speed < settings.NoGravityFloatUnder && spin < CalmSpin)
        {
            _looksFast = false;
        }

        _mix = Math.Clamp(_mix + ((_looksFast ? seconds : -seconds) / MixTime), 0, 1);
        _phase = (_phase + (seconds * (FloatLoopsPerSecond + (FlyIsFasterBy * _mix)))) % 1;
        (string clip, int frame) = FloatingPicture();
        ShowOrBounce(clip, frame);
    }

    private (string Clip, int Frame) FloatingPicture()
    {
        if (_mix > MidMixFrom)
        {
            return (_mix > FlyMixFrom ? FloatClipNames.Fly : FloatClipNames.Mid, (int)(_phase * FlyFrames));
        }

        double at = _phase * FloatFrames;
        return (int)at == BlinkFrame && at % 1 < BlinkPart ? (FloatClipNames.Blink, 0) : (FloatClipNames.Floating, (int)at);
    }

    private void SwimIfDue(double seconds)
    {
        if (Math.Abs(Angles.Wrap(body.Angle)) > TiltedFrom)
        {
            _swim = new Swim { OnlyTurnsUpright = true };
            return;
        }

        _swimsIn -= seconds;
        if (_swimsIn < 0)
        {
            double at = body.X / body.Room.Width;
            body.FacesRight = at < SideOfTheRoom || (at <= 1 - SideOfTheRoom && random.NextDouble() < 0.5);
            _swim = new Swim
            {
                LastsFor = random.Between(settings.NoGravitySwimsForMin, settings.NoGravitySwimsForMax).TotalSeconds,
                SpeedY = random.Between(-settings.NoGravitySwimUpDown, settings.NoGravitySwimUpDown),
            };
        }
    }

    private bool Paddle(Swim swim, double seconds)
    {
        swim.Time += seconds;
        double tilt = Angles.Wrap(body.Angle);
        body.Spin += ((-tilt * UprightPull) - (body.Spin * UprightDrag)) * seconds;
        if (swim.OnlyTurnsUpright)
        {
            double keeps = Math.Exp(-seconds * PaddlingSlows);
            body.SpeedX *= keeps;
            body.SpeedY *= keeps;
        }
        else
        {
            double toward = body.FacesRight ? settings.NoGravitySwimSpeed : -settings.NoGravitySwimSpeed;
            body.SpeedX += (toward - body.SpeedX) * seconds * SwimSpeedsUp;
            body.SpeedY += (swim.SpeedY - body.SpeedY) * seconds * SwimRises;
        }

        bool isDone = swim.OnlyTurnsUpright
            ? Math.Abs(tilt) < UprightWithin && Math.Abs(body.Spin) < UprightSpinUnder
            : swim.Time > swim.LastsFor;
        if (swim.EndsAt is null && swim.Time > SwimShortest && isDone)
        {
            swim.EndsAt = swim.Time;
        }

        if (swim.Time > swim.EndsAt + PaddleEnds)
        {
            _swim = null;
            _phase = 0;
            _looksFast = false;
            _slowFor = settings.NoGravitySwimAfter.TotalSeconds;
            _swimsIn = random.Between(settings.NoGravityRestsMin, settings.NoGravityRestsMax).TotalSeconds;
            return false;
        }

        _phase = (_phase + (seconds * PaddleLoopsPerSecond)) % 1;
        bool isHalfway = swim.Time < PaddleStarts || swim.EndsAt is not null;
        ShowOrBounce(isHalfway ? FloatClipNames.PaddleHalfway : FloatClipNames.Paddle, (int)(_phase * PaddleFrames));
        return true;
    }

    private void ShowOrBounce(string clip, int frame)
    {
        if (body.NextWall(body.EdgesIn(clip, frame)) is { } ahead)
        {
            double speed = ahead.Wall.SpeedInto(body.SpeedX, body.SpeedY);
            if (speed > settings.NoGravitySoftHit)
            {
                TurnPawsTo(ahead);
                BodyPart part = ahead.Wall.PartFacingIt(body.Angle + (body.Spin * Math.Max(0, ahead.In)), body.FacesRight);
                if (ahead.In <= _bouncing.StartsBefore(part, speed))
                {
                    _swim = null;
                    Bounce = _bouncing.Start(part, ahead);
                    GoOnBouncing(Bounce, 0);
                    return;
                }
            }
            else if (ahead.In <= 0)
            {
                TouchSoftly(ahead.Wall, speed);
            }
        }

        body.Show(clip, frame);
    }

    private void TurnPawsTo(WallAhead ahead)
    {
        double turn = Angles.Wrap(ahead.Wall.AngleWithPawsOnIt - body.Angle);
        if (_seesItComing && _swim is null && ahead.In < settings.NoGravityLookAhead.TotalSeconds && ahead.In > TooLateToTurn && Math.Abs(turn) < TurnsAtMost)
        {
            body.Spin += (Math.Clamp(turn / ahead.In, -TurnSpinMost, TurnSpinMost) - body.Spin) * TurnsBy;
        }
    }

    private void TouchSoftly(Wall wall, double speed)
    {
        body.SpeedX -= SoftBounce * speed * wall.X;
        body.SpeedY -= SoftBounce * speed * wall.Y;
        body.Spin *= SoftKeepsSpin;
        if (speed > SoftHeardFrom)
        {
            effects.Play(SoundNames.Land, 0.08, 1.3);
        }

        if (_swim is { OnlyTurnsUpright: false })
        {
            body.FacesRight = wall.X < 0;
        }
    }
}
