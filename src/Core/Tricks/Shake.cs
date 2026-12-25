using Core.Settings;

namespace Core.Tricks;

public class Shake(RondaSettings settings)
{
    private double _furthest;
    private int _direction;
    private int _turns;

    public bool IsEnough => _turns >= settings.PawShakeTurns;

    public void StartFrom(double height)
    {
        _furthest = height;
        _direction = 0;
        _turns = 0;
    }

    public void MoveTo(double height)
    {
        double moved = height - _furthest;
        if (_direction != 0 && Math.Sign(moved) == _direction)
        {
            _furthest = height;
        }
        else if (Math.Abs(moved) >= settings.PawShakeMove)
        {
            _turns += _direction == 0 ? 0 : 1;
            _direction = Math.Sign(moved);
            _furthest = height;
        }
    }
}
