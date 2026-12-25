using System.Runtime.InteropServices;

using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

using Core.Animation;

namespace App.Services;

public class RopePainter
{
    private const int Size = SpriteFacts.RopePictureSize;

    private const int Ink = unchecked((int)0xFF2A1A2E);
    private const int Blue = unchecked((int)0xFF3F8AE6);
    private const int Red = unchecked((int)0xFFDC4448);
    private const int White = unchecked((int)0xFFFBF9FF);
    private const int Shade = unchecked((int)0xFFDEDAE6);
    private const int DarkShade = unchecked((int)0xFFA9A3B8);
    private const double StrandHalfWidth = 1.38;
    private const int KnotReach = 7;

    private readonly int[] _pixels = new int[Size * Size];

    public WriteableBitmap Picture { get; } = new(new PixelSize(Size, Size), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);

    public void Paint(IReadOnlyList<SpritePoint> points, bool hasKnotAtBothEnds)
    {
        Array.Clear(_pixels);
        SpritePoint[] rope = [.. points];
        PaintStrand(rope);
        PaintKnot(rope[^1], rope[^2]);
        if (hasKnotAtBothEnds)
        {
            PaintKnot(rope[0], rope[1]);
        }

        Outline();
        using ILockedFramebuffer buffer = Picture.Lock();
        for (int y = 0; y < Size; y++)
        {
            Marshal.Copy(_pixels, y * Size, buffer.Address + (y * buffer.RowBytes), Size);
        }
    }

    private void PaintStrand(SpritePoint[] rope)
    {
        double[] nearest = new double[Size * Size];
        Array.Fill(nearest, StrandHalfWidth);
        double before = 0;
        for (int each = 0; each < rope.Length - 1; each++)
        {
            SpritePoint from = rope[each];
            SpritePoint to = rope[each + 1];
            double length = Math.Max(double.Hypot(to.X - from.X, to.Y - from.Y), 0.01);
            double alongX = (to.X - from.X) / length;
            double alongY = (to.Y - from.Y) / length;
            ForEachPixelAround(from, to, 2, (x, y, at) =>
            {
                double px = x + 0.5 - from.X;
                double py = y + 0.5 - from.Y;
                double along = Math.Clamp((px * alongX) + (py * alongY), 0, length);
                double distance = double.Hypot(px - (along * alongX), py - (along * alongY));
                if (distance < nearest[at])
                {
                    nearest[at] = distance;
                    _pixels[at] = StrandColour(before + along, (alongX * py) - (alongY * px));
                }
            });
            before += length;
        }
    }

    private void PaintKnot(SpritePoint end, SpritePoint before)
    {
        double length = Math.Max(double.Hypot(end.X - before.X, end.Y - before.Y), 0.01);
        double alongX = (end.X - before.X) / length;
        double alongY = (end.Y - before.Y) / length;
        ForEachPixelAround(end, end, KnotReach, (x, y, at) =>
        {
            double px = x + 0.5 - end.X;
            double py = y + 0.5 - end.Y;
            if (KnotColour((px * alongX) + (py * alongY), (alongX * py) - (alongY * px)) is { } colour)
            {
                _pixels[at] = colour;
            }
        });
    }

    private void Outline()
    {
        int[] ink = [.. Enumerable.Range(0, _pixels.Length).Where(at => _pixels[at] == 0 && TouchesRope(at))];
        foreach (int at in ink)
        {
            _pixels[at] = Ink;
        }
    }

    private bool TouchesRope(int at)
    {
        int x = at % Size;
        return (x > 0 && _pixels[at - 1] != 0)
            || (x < Size - 1 && _pixels[at + 1] != 0)
            || (at >= Size && _pixels[at - Size] != 0)
            || (at < _pixels.Length - Size && _pixels[at + Size] != 0);
    }

    private static int StrandColour(double along, double side)
    {
        double turn = (along + (side * 1.1)) / 6;
        double phase = turn - Math.Floor(turn);
        return phase switch
        {
            < 0.2 => Blue,
            > 0.5 and < 0.7 => Red,
            _ => side > 0.4 ? Shade : White,
        };
    }

    private static int? KnotColour(double past, double side)
    {
        if (((past / 2.6) * (past / 2.6)) + ((side / 2.9) * (side / 2.9)) < 1)
        {
            if (side + (past * 0.6) < -1)
            {
                return White;
            }

            return Math.Abs(side - (past * 0.5)) < 0.55 ? Red : side > 1.2 ? DarkShade : Shade;
        }

        if (past > 0 && past < 5.6 - (0.5 * Math.Abs(side)) && Math.Abs(side) < 1.2 + (0.26 * past))
        {
            int[] threads = [Blue, White, Shade];
            return threads[(int)Math.Floor((side * 0.9) + 9) % threads.Length];
        }

        return null;
    }

    private static void ForEachPixelAround(SpritePoint from, SpritePoint to, int margin, Action<int, int, int> paint)
    {
        int left = Math.Max(0, (int)Math.Floor(Math.Min(from.X, to.X)) - margin);
        int right = Math.Min(Size - 1, (int)Math.Ceiling(Math.Max(from.X, to.X)) + margin);
        int top = Math.Max(0, (int)Math.Floor(Math.Min(from.Y, to.Y)) - margin);
        int bottom = Math.Min(Size - 1, (int)Math.Ceiling(Math.Max(from.Y, to.Y)) + margin);
        for (int y = top; y <= bottom; y++)
        {
            for (int x = left; x <= right; x++)
            {
                paint(x, y, (y * Size) + x);
            }
        }
    }
}
