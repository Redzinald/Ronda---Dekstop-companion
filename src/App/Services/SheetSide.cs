using SkiaSharp;

namespace App.Services;

public record SheetSide(SKImage Picture, float X, float Y, float Width, float Height, double DrawnY, double DrawnHeight);
