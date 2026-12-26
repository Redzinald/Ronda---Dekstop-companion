using Core.Animation;
using Core.Duck;

namespace Tests.Duck;

public static class RoundDuck
{
    private const int Size = SpriteFacts.DuckPictureSize;
    private const double Middle = Size / 2.0;

    public static DuckShape Shape { get; } = new([.. Enumerable.Range(0, SpriteFacts.DuckSquashRows * Size * SpriteFacts.DuckAngles * Size).Select(IsSolid)]);

    // An egg of 9 x 7 px, turned by the column and flattened by the row like props/duck.png.
    private static bool IsSolid(int at)
    {
        int width = SpriteFacts.DuckAngles * Size;
        (int row, int y) = Math.DivRem(at / width, Size);
        (int column, int x) = Math.DivRem(at % width, Size);
        double turned = column * Math.Tau / SpriteFacts.DuckAngles;
        double flatDown = row <= SpriteFacts.DuckSquashLevels ? 1 + (0.2 * row) : 1;
        double flatSideways = row > SpriteFacts.DuckSquashLevels ? 1 + (0.2 * (row - SpriteFacts.DuckSquashLevels)) : 1;
        double across = (x + 0.5 - Middle) * flatSideways;
        double down = (y + 0.5 - Middle) * flatDown;
        double along = (across * Math.Cos(turned)) + (down * Math.Sin(turned));
        double side = (down * Math.Cos(turned)) - (across * Math.Sin(turned));
        return (along * along / 81) + (side * side / 49) < 1;
    }
}
