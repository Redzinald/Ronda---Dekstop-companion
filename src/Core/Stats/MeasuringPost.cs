namespace Core.Stats;

public static class MeasuringPost
{
    public const int PuppyArmWidth = 92;
    public const int GrownArmWidth = 100;
    private const int BeamTop = 434;
    private const int PixelsPerCm = 2;
    private const int ArmHeight = 8;
    private const int DateAbove = 7;

    public static int ArmTop(int cm)
    {
        return BeamTop - (PixelsPerCm * cm) - ArmHeight;
    }

    public static int DateTop(int cm)
    {
        return BeamTop - (PixelsPerCm * cm) - DateAbove;
    }
}
