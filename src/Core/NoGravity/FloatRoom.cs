using Core.Ground;
using Core.Pet;

namespace Core.NoGravity;

public record FloatRoom(SpaceWithoutTaskbar WorkArea, double Scale)
{
    public double Width => WorkArea.Width / Scale;

    public double Height => WorkArea.Height / Scale;

    public double XOf(double screenX)
    {
        return (screenX - WorkArea.X) / Scale;
    }

    public double YOf(double screenY)
    {
        return (screenY - WorkArea.Y) / Scale;
    }

    public double ScreenXOf(double x)
    {
        return WorkArea.X + (x * Scale);
    }

    public double ScreenYOf(double y)
    {
        return WorkArea.Y + (y * Scale);
    }

    public Coordinates OnScreen(double x, double y)
    {
        return new Coordinates((int)Math.Round(ScreenXOf(x)), (int)Math.Round(ScreenYOf(y)));
    }
}
