using Core.Animation;
using Core.Pet;

namespace Core.Duck;

public class DuckShape
{
    private const int Size = SpriteFacts.DuckPictureSize;
    private const double Middle = Size / 2.0;

    private readonly DuckReach[,] _reaches = new DuckReach[SpriteFacts.DuckAngles, SpriteFacts.DuckSquashRows];

    public DuckShape(IReadOnlyList<bool> solidPixels)
    {
        for (int column = 0; column < SpriteFacts.DuckAngles; column++)
        {
            for (int row = 0; row < SpriteFacts.DuckSquashRows; row++)
            {
                _reaches[column, row] = Measure(solidPixels, column, row);
            }
        }
    }

    public static int ColumnAt(double angle, Facing facing)
    {
        int column = (int)Math.Round(-facing.Sign() * angle * SpriteFacts.DuckAngles / 360) % SpriteFacts.DuckAngles;
        return column < 0 ? column + SpriteFacts.DuckAngles : column;
    }

    public DuckReach ReachOf(double angle, Facing facing, int row = 0)
    {
        DuckReach reach = _reaches[ColumnAt(angle, facing), row];
        return facing == Facing.Left ? reach : reach with { Left = reach.Right, Right = reach.Left };
    }

    private static DuckReach Measure(IReadOnlyList<bool> solid, int column, int row)
    {
        (int left, int right, int top, int bottom) = (Size, 0, Size, 0);
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                if (solid[(((row * Size) + y) * SpriteFacts.DuckAngles * Size) + (column * Size) + x])
                {
                    left = Math.Min(left, x);
                    right = Math.Max(right, x + 1);
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y + 1);
                }
            }
        }

        return new DuckReach(Middle - left, right - Middle, Middle - top, bottom - Middle);
    }
}
