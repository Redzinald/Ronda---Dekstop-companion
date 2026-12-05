namespace Core.Animation;

public static class ClipChooser
{
    public const string IdleLoop = "idle_loop";
    public const string DraggedLoop = "dragged_loop";

    public static string For(bool isDragged, bool isFalling)
    {
        return isDragged || isFalling ? DraggedLoop : IdleLoop;
    }
}
