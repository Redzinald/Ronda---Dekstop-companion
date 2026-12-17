using Core.Pet;

namespace Core.Menu;

public record MenuSpot(Coordinates WindowPosition, double Scaling, MenuSide Side, int TailTipY)
{
    public int TailTipX => Side == MenuSide.LeftOfPet ? MenuLayout.TailTipX : MenuLayout.CardWidth - MenuLayout.TailTipX;

    public bool CatchesMouse(Coordinates cursor)
    {
        (int x, int y) = cursor - WindowPosition;
        double cardX = (x / Scaling) - MenuLayout.WindowMargin;
        double cardY = (y / Scaling) - MenuLayout.WindowMargin;
        return IsOnCard(cardX, cardY) || IsOnTail(cardX, cardY);
    }

    private static bool IsOnCard(double x, double y)
    {
        double left = -MenuLayout.EdgeWidth;
        double top = -MenuLayout.EdgeWidth;
        double right = MenuLayout.CardWidth + MenuLayout.EdgeWidth;
        double bottom = MenuLayout.CardHeight + MenuLayout.EdgeWidth;
        if (x < left || y < top || x >= right || y >= bottom)
        {
            return false;
        }

        double radius = MenuLayout.CornerRadius + MenuLayout.EdgeWidth;
        double intoCornerX = Math.Max(Math.Max(left + radius - x, x - (right - radius)), 0);
        double intoCornerY = Math.Max(Math.Max(top + radius - y, y - (bottom - radius)), 0);
        return (intoCornerX * intoCornerX) + (intoCornerY * intoCornerY) <= radius * radius;
    }

    private bool IsOnTail(double x, double y)
    {
        double outOfCard = Side == MenuSide.LeftOfPet ? x - MenuLayout.CardWidth : -x;
        return outOfCard >= 0 && outOfCard < MenuLayout.TailReach && Math.Abs(y - TailTipY) <= MenuLayout.TailHalfHeight;
    }
}
