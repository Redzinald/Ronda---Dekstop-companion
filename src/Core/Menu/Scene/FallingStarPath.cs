namespace Core.Menu.Scene;

public record FallingStarPath(
    TimeSpan First,
    TimeSpan Period,
    ScenePoint Start,
    ScenePoint Move,
    TimeSpan MoveTime,
    int Steps,
    TimeSpan FullyVisibleUntil,
    TimeSpan GoneAt)
{
    public ScenePoint? PositionAt(double t, double fadeInShare)
    {
        if (OpacityAt(t, fadeInShare) <= 0)
        {
            return null;
        }

        double q = Math.Min(1, Math.Floor(SinceStart(t) / MoveTime.TotalSeconds * Steps) / Steps);
        return new ScenePoint(Start.X + (Move.X * q), Start.Y + (Move.Y * q));
    }

    public double OpacityAt(double t, double fadeInShare)
    {
        if (t < First.TotalSeconds)
        {
            return 0;
        }

        double s = SinceStart(t);
        double fadeIn = Period.TotalSeconds * fadeInShare;
        if (s < fadeIn)
        {
            return s / fadeIn;
        }

        if (s <= FullyVisibleUntil.TotalSeconds)
        {
            return 1;
        }

        double fadeOut = GoneAt.TotalSeconds - FullyVisibleUntil.TotalSeconds;
        return Math.Max(0, (GoneAt.TotalSeconds - s) / fadeOut);
    }

    private double SinceStart(double t)
    {
        return (t - First.TotalSeconds) % Period.TotalSeconds;
    }
}
