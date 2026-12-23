namespace Core.Clothes;

/// <summary>
/// One frame of a piece of clothing on him: the part of the picture <paramref name="File"/> (under Assets/Sprites) to
/// draw, and where its top-left goes in his 96 px frame, in sprite pixels. X and Y can be negative or reach past 96:
/// hats, the cone and the party blowout stick out of his frame by up to 16 px.
/// </summary>
public record ClothesOverlayPiece(string File, int SourceX, int SourceY, int Width, int Height, int X, int Y);
