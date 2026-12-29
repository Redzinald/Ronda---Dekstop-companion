using Core.Settings;
using Core.Sound;

namespace Core.NoGravity;

public class ScruffSwing(FloatingBody body, FloatEffects effects, RondaSettings settings)
{
    private const double ScruffTowardNose = 12;
    private const double ScruffAbove = 15;
    private const double HandSmoothing = 0.035;
    private const double PulledByStarting = 0.8;
    private const double PulledByMoving = 7;
    private const double SwingDrag = 1.1;
    private const double MaxSwing = 14;
    private const double LookSmoothing = 9;
    private const double SlowLoopsPerSecond = 0.25;
    private const double FastestLoopsAt = 400;
    private const int PullFrames = 8;
    private const int FloatFrames = 16;
    private const double ShortestThrow = 0.016;
    private const double SpinThrows = 0.5;

    private readonly Queue<HandSample> _trail = [];
    private double _offsetX;
    private double _offsetY;
    private double _x;
    private double _y;
    private double _speedX;
    private double _speedY;
    private double _looksAsFastAs;
    private double _phase;
    private double _time;

    public void Grab(double handX, double handY)
    {
        (double scruffX, double scruffY) = Scruff();
        _x = body.X + scruffX;
        _y = body.Y + scruffY;
        _offsetX = _x - handX;
        _offsetY = _y - handY;
        _speedX = 0;
        _speedY = 0;
        _looksAsFastAs = 0;
        _time = 0;
        _trail.Clear();
        _trail.Enqueue(new HandSample(0, handX, handY));
        body.SpeedX = 0;
        body.SpeedY = 0;
        effects.Play(SoundNames.Yip, 0.45);
    }

    public void ChangeRoom(FloatRoom from, FloatRoom to)
    {
        _x = to.XOf(from.ScreenXOf(_x));
        _y = to.YOf(from.ScreenYOf(_y));
        HandSample[] trail = [.. _trail];
        _trail.Clear();
        foreach (HandSample sample in trail)
        {
            _trail.Enqueue(sample with { X = to.XOf(from.ScreenXOf(sample.X)), Y = to.YOf(from.ScreenYOf(sample.Y)) });
        }
    }

    public void MoveHand(double seconds, double handX, double handY)
    {
        _time += seconds;
        _trail.Enqueue(new HandSample(_time, handX, handY));
        while (_trail.Count > 1 && _time - _trail.Peek().Time >= settings.NoGravityThrowMeasuredOver.TotalSeconds)
        {
            _ = _trail.Dequeue();
        }
    }

    public void Step(double seconds, double handX, double handY)
    {
        double fade = Math.Exp(-seconds / settings.NoGravityGrabFade.TotalSeconds);
        _offsetX *= fade;
        _offsetY *= fade;
        double x = handX + _offsetX;
        double y = handY + _offsetY;
        double follows = 1 - Math.Exp(-seconds / HandSmoothing);
        double speedX = _speedX + ((((x - _x) / seconds) - _speedX) * follows);
        double speedY = _speedY + ((((y - _y) / seconds) - _speedY) * follows);
        Swing((speedX - _speedX) / seconds, (speedY - _speedY) / seconds, speedX, speedY, seconds);
        (_x, _y, _speedX, _speedY) = (x, y, speedX, speedY);

        (double scruffX, double scruffY) = Scruff();
        body.X = _x - scruffX;
        body.Y = _y - scruffY;
        Show(seconds);
    }

    public double LetGo()
    {
        HandSample from = _trail.Peek();
        HandSample to = _trail.Last();
        double took = Math.Max(ShortestThrow, to.Time - from.Time);
        double speedX = (to.X - from.X) / took;
        double speedY = (to.Y - from.Y) / took;
        double speed = Math.Sqrt((speedX * speedX) + (speedY * speedY));
        double keeps = speed > settings.NoGravityMaxThrow ? settings.NoGravityMaxThrow / speed : 1;
        (double scruffX, double scruffY) = Scruff();
        body.Spin = Math.Clamp(body.Spin, -settings.NoGravityMaxSpin, settings.NoGravityMaxSpin);
        body.SpeedX = (speedX * keeps) + (body.Spin * scruffY * SpinThrows);
        body.SpeedY = (speedY * keeps) - (body.Spin * scruffX * SpinThrows);
        return speed;
    }

    private void Swing(double startsX, double startsY, double speedX, double speedY, double seconds)
    {
        (double scruffX, double scruffY) = Scruff();
        (double middleX, double middleY) = (-scruffX, -scruffY);
        double pullX = (-startsX * PulledByStarting) - ((speedX - (body.Spin * middleY)) * PulledByMoving);
        double pullY = (-startsY * PulledByStarting) - ((speedY + (body.Spin * middleX)) * PulledByMoving);
        double inertia = settings.NoGravityInertia + (middleX * middleX) + (middleY * middleY);
        double spin = body.Spin + (((middleX * pullY) - (middleY * pullX)) / inertia * seconds);
        body.Spin = Math.Clamp(spin * Math.Exp(-seconds * SwingDrag), -MaxSwing, MaxSwing);
        body.Angle += body.Spin * seconds;
    }

    private void Show(double seconds)
    {
        double speed = Math.Sqrt((_speedX * _speedX) + (_speedY * _speedY));
        _looksAsFastAs += (speed - _looksAsFastAs) * Math.Min(1, seconds * LookSmoothing);
        _phase = (_phase + (seconds * (SlowLoopsPerSecond + Math.Min(1, _looksAsFastAs / FastestLoopsAt)))) % 1;
        if (_looksAsFastAs > settings.NoGravityPullFrom)
        {
            string clip = _looksAsFastAs > settings.NoGravityPullHardFrom ? FloatClipNames.PullHard : FloatClipNames.Pull;
            body.Show(clip, (int)(_phase * PullFrames));
        }
        else
        {
            body.Show(FloatClipNames.Floating, (int)(_phase * FloatFrames));
        }
    }

    private (double X, double Y) Scruff()
    {
        return Angles.Rotate(body.FacesRight ? ScruffTowardNose : -ScruffTowardNose, -ScruffAbove, body.Angle);
    }
}
