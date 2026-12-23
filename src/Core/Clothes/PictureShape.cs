namespace Core.Clothes;

public class PictureShape(int width, bool[] solid)
{
    public bool IsSolidAt(int x, int y)
    {
        return solid[(y * width) + x];
    }
}
