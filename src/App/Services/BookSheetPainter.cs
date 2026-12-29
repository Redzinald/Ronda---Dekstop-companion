using SkiaSharp;

using Core.Rulebook;

namespace App.Services;

public static class BookSheetPainter
{
    public const double EyeHeight = 1500;
    public const int Spine = 352;

    private const double MiddleY = 234;
    private const double LightSteps = 26;

    private static readonly SKSamplingOptions PixelArt = new(SKFilterMode.Nearest);
    private static readonly SKColor Shade = new(70, 40, 18);

    public static void Swing(SKCanvas canvas, Func<double, double> angleAt, double width, SheetSide front, SheetSide back, int bookLeft)
    {
        int count = (int)Math.Round(width / 2);
        using SKPaint layer = new();
        using SKPaint shade = new() { BlendMode = SKBlendMode.SrcATop };
        _ = canvas.SaveLayer(layer);
        foreach (SheetStrip strip in StripsOf(angleAt, width, count).OrderBy(strip => strip.Lift))
        {
            bool showsFront = strip.ToX >= strip.FromX;
            SheetSide side = showsFront ? front : back;
            int left = (int)Math.Round(Math.Min(strip.FromX, strip.ToX));
            int right = Math.Max(left + 1, (int)Math.Round(Math.Max(strip.FromX, strip.ToX)));
            int top = Even(BookLayout.BookTop + MiddleY + ((side.DrawnY - MiddleY) * strip.Closeness));
            int height = Even(side.DrawnHeight * strip.Closeness);
            float pictureStrip = side.Width / count;
            float pictureX = showsFront ? side.X + (strip.Index * pictureStrip) : side.X + side.Width - ((strip.Index + 1) * pictureStrip);
            SKRect target = SKRect.Create(bookLeft + Spine + left, top, right - left, height);
            canvas.DrawImage(side.Picture, SKRect.Create(pictureX, side.Y, pictureStrip, side.Height), target, PixelArt);

            double light = showsFront ? -0.30 * Math.Sin(strip.Angle) : 0.06 - (0.20 * Math.Sin(strip.Angle));
            double step = Math.Round(light * LightSteps) / LightSteps;
            if (step < 0)
            {
                shade.Color = Shade.WithAlpha(ToAlpha(-step));
                canvas.DrawRect(SKRect.Create(target.Left, -BookLayout.StageTop, target.Width, BookLayout.WindowHeight), shade);
            }
        }

        canvas.Restore();
    }

    public static int Even(double value)
    {
        return (int)Math.Round(value / 2) * 2;
    }

    public static byte ToAlpha(double opacity)
    {
        return (byte)Math.Round(Math.Clamp(opacity, 0, 1) * byte.MaxValue);
    }

    private static List<SheetStrip> StripsOf(Func<double, double> angleAt, double width, int count)
    {
        List<SheetStrip> strips = [];
        double x = 0;
        double lift = 0;
        double closeness = 1;
        for (int i = 0; i < count; i++)
        {
            double angle = angleAt((i + 0.5) / count);
            double nextX = x + (Math.Cos(angle) * width / count);
            double nextLift = Math.Max(0, lift + (Math.Sin(angle) * width / count));
            double nextCloseness = EyeHeight / (EyeHeight - nextLift);
            strips.Add(new SheetStrip(i, x * closeness, nextX * nextCloseness, (closeness + nextCloseness) / 2, lift + nextLift, angle));
            (x, lift, closeness) = (nextX, nextLift, nextCloseness);
        }

        return strips;
    }
}
