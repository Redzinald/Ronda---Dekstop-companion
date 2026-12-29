using Core.Pet;

namespace Core.Ground;

public record SpaceWithoutTaskbar(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;

    public int Bottom => Y + Height;

    public int RoomToward(Facing facing, int dogX, DogWindowDimensions window)
    {
        return facing == Facing.Left ? dogX - X : Right - dogX - window.Width;
    }

    public Facing SideWithMoreRoom(int dogX, DogWindowDimensions window)
    {
        return RoomToward(Facing.Left, dogX, window) > RoomToward(Facing.Right, dogX, window) ? Facing.Left : Facing.Right;
    }

    public int KeepInside(int dogX, DogWindowDimensions window)
    {
        return Math.Clamp(dogX, X, Math.Max(X, Right - window.Width));
    }

    public int JustOutside(Facing side, DogWindowDimensions window)
    {
        return side == Facing.Left ? X - window.Width : Right;
    }
}
