namespace Core.NoGravity;

public class WallBounce(BodyPart part, Wall wall, double turnTo)
{
    public BodyPart Part => part;

    public Wall Wall => wall;

    public double TurnTo => turnTo;

    public string Clip { get; } = FloatClipNames.BounceOff(part);

    public double Frames { get; set; }

    public bool HasHit { get; set; }

    public bool HasLeft { get; set; }

    public double HitSpeed { get; set; }

    public double LeaveSpeedX { get; set; }

    public double LeaveSpeedY { get; set; }

    public double LeaveSpin { get; set; }

    public double Slide { get; set; }
}
