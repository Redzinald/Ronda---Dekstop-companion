namespace Core.Petting;

public record RubArea(int Left, int Top, int Right, int Bottom)
{
    public bool Contains(double x, double y)
    {
        return x >= Left && x <= Right && y >= Top && y <= Bottom;
    }
}
