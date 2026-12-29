namespace Core.NoGravity;

public record FloatPicture(int X, int Y, BodyEdges Edges)
{
    public int Width => (int)(Edges.Right - Edges.Left);

    public int Height => (int)(Edges.Bottom - Edges.Top);
}
