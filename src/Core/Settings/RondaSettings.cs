namespace Core.Settings;

public record RondaSettings
{
    public double Gravity { get; init; } = 1500;

    public TimeSpan CursorCheckInterval { get; init; } = TimeSpan.FromMilliseconds(30);

    public int PixelDiffOnDragTurn { get; init; } = 4;
}
