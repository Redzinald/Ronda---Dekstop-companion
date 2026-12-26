using Core.Settings;

namespace Core.Duck;

public class HeadTilt(RondaSettings settings)
{
    private const int StraightFrame = 6;

    private double _angle;
    private double _speed;
    private int _side = -1;
    private int _ticksLeft;

    public bool IsTilted => _ticksLeft > 0 || Math.Abs(_angle) >= settings.DuckTiltStep / 2 || Math.Abs(_speed) >= settings.DuckTiltStep / 2;

    public void Hear()
    {
        _side = -_side;
        _ticksLeft = settings.DuckTiltTicks;
    }

    public int NextFrame()
    {
        double to = _ticksLeft > 0 ? _side * settings.DuckTiltAngle : 0;
        _ticksLeft = Math.Max(0, _ticksLeft - 1);
        _speed = (_speed + ((to - _angle) * settings.DuckTiltPull)) * settings.DuckTiltKeeps;
        _angle += _speed;
        return Math.Clamp((int)Math.Round(_angle / settings.DuckTiltStep) + StraightFrame, 0, 2 * StraightFrame);
    }
}
