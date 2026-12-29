namespace Core.NoGravity;

public readonly record struct FloatPose(string Clip, int Frame, int Row, int QuarterTurns, bool FacesRight)
{
    private static readonly int[] Cosines = [1, 0, -1, 0];
    private static readonly int[] Sines = [0, 1, 0, -1];

    public int Cosine => Cosines[QuarterTurns];

    public int Sine => Sines[QuarterTurns];

    public int Mirror => FacesRight ? -1 : 1;

    public (double X, double Y) Unturned(double x, double y)
    {
        double unmirrored = x * Mirror;
        return ((Cosine * unmirrored) + (Sine * y), (Cosine * y) - (Sine * unmirrored));
    }
}
