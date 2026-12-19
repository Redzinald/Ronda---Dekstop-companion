namespace Core.Menu.Scene;

public record FireflyGlow(TimeSpan HalfCycle, TimeSpan Shift, bool StartsDark)
{
    public double At(double t)
    {
        double wave = 0.5 * Math.Cos(Math.PI * (t + Shift.TotalSeconds) / HalfCycle.TotalSeconds);
        return StartsDark ? 0.5 - wave : 0.5 + wave;
    }
}
