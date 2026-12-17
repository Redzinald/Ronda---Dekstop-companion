namespace Core.Menu;

public static class MenuLayout
{
    public const int CardWidth = 428;
    public const int CardHeight = 634;
    public const int CornerRadius = 22;
    public const int EdgeWidth = 2;
    public const int WindowMargin = 56;
    public const int WindowWidth = CardWidth + (2 * WindowMargin);
    public const int WindowHeight = CardHeight + (2 * WindowMargin);
    public const int GapToPet = 26;
    public const int AbovePetBottom = 42;
    public const int TailTipX = 453;
    public const int TailTipY = 550;
    public const int TailReach = 29;
    public const int TailHalfHeight = 21;
    public const int TailTipMinY = CornerRadius + TailHalfHeight;
    public const int TailTipMaxY = CardHeight - CornerRadius - TailHalfHeight;
}
