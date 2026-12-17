namespace Core.Animation;

public record CubicBezier(double X1, double Y1, double X2, double Y2)
{
    private const int Steps = 40;

    public double Ease(double x)
    {
        if (x <= 0)
        {
            return 0;
        }

        if (x >= 1)
        {
            return 1;
        }

        double low = 0;
        double high = 1;
        for (int i = 0; i < Steps; i++)
        {
            double t = (low + high) / 2;
            if (Curve(X1, X2, t) < x)
            {
                low = t;
            }
            else
            {
                high = t;
            }
        }

        return Curve(Y1, Y2, (low + high) / 2);
    }

    private static double Curve(double first, double second, double t)
    {
        double rest = 1 - t;
        return (3 * rest * rest * t * first) + (3 * rest * t * t * second) + (t * t * t);
    }
}
