using Core.Ground;
using Core.Pet;

namespace Core.Rulebook;

public static class BookLayout
{
    public const int WindowWidth = 1440;
    public const int WindowHeight = 1100;
    public const int StageLeft = 240;
    public const int StageTop = 164;
    public const int BookLeft = 128;
    public const int BookTop = 150;
    public const int BookWidth = 760;
    public const int BookHeight = 468;
    public const int ClosedLeft = 296;
    public const int LastPage = 8;

    public static readonly IReadOnlyList<(int X, int Y)> Bites =
    [
        (324, 64), (236, 52), (136, 48), (40, 88), (344, 184), (40, 224),
        (194, 184), (340, 292), (44, 352), (324, 396), (104, 424), (194, 352),
    ];

    public static Coordinates WindowCorner(SpaceWithoutTaskbar workArea, double scale)
    {
        return new Coordinates(
            workArea.X + (int)Math.Round((workArea.Width - (WindowWidth * scale)) / 2),
            workArea.Y + (int)Math.Round((workArea.Height - (WindowHeight * scale)) / 2));
    }

    public static Coordinates WindowCornerWhenHeld(Coordinates cursor, double heldAtX, double heldAtY, double scale)
    {
        return new Coordinates(cursor.X - (int)Math.Round(heldAtX * scale), cursor.Y - (int)Math.Round(heldAtY * scale));
    }

    public static bool IsOnTheOpenBook(double windowX, double windowY)
    {
        return IsInside(windowX - StageLeft - BookLeft, windowY - StageTop - BookTop, 0, 0, BookWidth, BookHeight);
    }

    public static BookCommand? CommandAt(double windowX, double windowY, int page)
    {
        double x = windowX - StageLeft - BookLeft;
        double y = windowY - StageTop - BookTop;
        if (IsInside(x, y, 624, 36, 36, 36))
        {
            return BookCommand.Close;
        }

        if (IsInside(x, y, 324, 128, 52, 62))
        {
            return BookCommand.GoTo(0);
        }

        if (IsInside(x, y, 610, 376, 58, 52))
        {
            return BookCommand.Next;
        }

        if (page > 0 && IsInside(x, y, 34, 376, 52, 52))
        {
            return BookCommand.Previous;
        }

        for (int i = 0; i < LastPage; i++)
        {
            bool isOnTab = IsInside(x, y, 680, 38 + (48 * i), 66, 36);
            bool isInList = page == 0 && IsInside(x, y, 404, 43 + (44 * i), 262, 36);
            if (isOnTab || isInList)
            {
                return BookCommand.GoTo(i + 1);
            }
        }

        return null;
    }

    private static bool IsInside(double x, double y, int left, int top, int width, int height)
    {
        return x >= left && x < left + width && y >= top && y < top + height;
    }
}
