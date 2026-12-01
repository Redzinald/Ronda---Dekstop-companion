namespace Core.Ground;


public record SpaceWithoutTaskbar(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;

    public int Bottom => Y + Height;
}
