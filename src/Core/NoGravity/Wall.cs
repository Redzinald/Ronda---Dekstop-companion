namespace Core.NoGravity;

public readonly record struct Wall(int X, int Y)
{
    private const double QuarterTurn = Math.PI / 2;
    private const double DegreesPerRadian = 180 / Math.PI;
    private const double PawsPointAt = 90;
    private const double BackPointsAt = -90;
    private const double PawsReach = 55;
    private const double BackReaches = 52;
    private const double BumEnds = 90;

    public static readonly Wall Left = new(-1, 0);
    public static readonly Wall Right = new(1, 0);
    public static readonly Wall Top = new(0, -1);
    public static readonly Wall Bottom = new(0, 1);

    public double AngleWithPawsOnIt => Math.Atan2(Y, X) - QuarterTurn;

    public double SpeedInto(double speedX, double speedY)
    {
        return (speedX * X) + (speedY * Y);
    }

    public BodyPart PartFacingIt(double angle, bool facesRight)
    {
        (double x, double y) = Angles.Rotate(X, Y, -angle);
        double degrees = Math.Atan2(y, facesRight ? -x : x) * DegreesPerRadian;
        if (Math.Abs(degrees - PawsPointAt) <= PawsReach)
        {
            return BodyPart.Paws;
        }

        if (Math.Abs(degrees - BackPointsAt) <= BackReaches)
        {
            return BodyPart.Back;
        }

        return Math.Abs(degrees) < BumEnds ? BodyPart.Bum : BodyPart.Nose;
    }
}
