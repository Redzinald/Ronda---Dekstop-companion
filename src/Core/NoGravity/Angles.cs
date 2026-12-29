namespace Core.NoGravity;

public static class Angles
{
    public static double Wrap(double angle)
    {
        return angle - (Math.Tau * Math.Round(angle / Math.Tau));
    }

    public static (double X, double Y) Rotate(double x, double y, double angle)
    {
        (double sin, double cos) = Math.SinCos(angle);
        return ((x * cos) - (y * sin), (x * sin) + (y * cos));
    }
}
