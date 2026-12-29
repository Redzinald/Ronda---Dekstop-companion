namespace Core.Rulebook;

public record BookScrap(double X, double Y, double SpeedX, double SpeedY, int Width, int Height, int Colour, int Age, int GoneAtAge)
{
    private const double SlowDown = 0.84;

    public BookScrap Moved()
    {
        return this with { X = X + SpeedX, Y = Y + SpeedY, SpeedX = SpeedX * SlowDown, SpeedY = SpeedY * SlowDown, Age = Age + 1 };
    }
}
