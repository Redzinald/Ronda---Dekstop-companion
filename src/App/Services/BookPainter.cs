using SkiaSharp;

using Core.Rulebook;
using Core.Settings;

using static App.Services.BookSheetPainter;

namespace App.Services;

public class BookPainter(RondaSettings settings)
{
    private const int Left = BookLayout.BookLeft;
    private const int Top = BookLayout.BookTop;
    private const int ClosedLeft = BookLayout.ClosedLeft;
    private const int ClosedWidth = 392;
    private const int BookHeight = BookLayout.BookHeight;
    private const int LidX = 16;
    private const int LidY = 20;
    private const int LidWidth = 328;
    private const int LidHeight = 408;
    private const int LidLeftWhenClosed = ClosedLeft + LidX - Spine;
    private const int HalfWidth = 344;
    private const int HalfHeight = 440;
    private const int PaperWidth = 316;
    private const int PaperY = 28;
    private const int PaperHeight = 398;
    private const int TabsX = 682;
    private const int TabsXBehindTheLid = 697;
    private const int TabsSlide = 60;
    private const int EatenColumns = 4;

    private static readonly SKSamplingOptions PixelArt = new(SKFilterMode.Nearest);
    private static readonly SKColor GroundShadow = new(20, 14, 10);
    private static readonly SKColor PageShadow = new(70, 40, 18);
    private static readonly SKColor LidShadow = new(30, 12, 8);
    private static readonly SKColor LidEdge = new(0x5a, 0x15, 0x15);
    private static readonly SKColor[] ScrapColours = [new(0xf8, 0xed, 0xda), new(0xa8, 0x2c, 0x2a), new(0xd8, 0xc4, 0x9c), new(0x8f, 0x24, 0x23), new(0xf8, 0xed, 0xda)];
    private static readonly (double Scale, double Turn, int Shake)[] Slap = [(0.965, 0, 6), (0.985, 0, -6), (1.03, 0.012, 4), (1.05, 0.018, -2), (1.045, 0.014, 0), (1.02, 0.006, 0), (0.99, 0, 2), (1, 0, 0)];
    private static readonly int[] CollarDrops = [-150, -118, -76, -30, 6, 10, 4, -2, 0];
    private static readonly int[] CollarGoes = [0, 6, -20, -70, -130];
    private static readonly int[] TagSwing = [0, 2, 4, 4, 2, 0, -2, -4, -4, -2, 0, 2, 2, 0];
    private static readonly double[] LidLands = [0.98, 0.99, 1.01, 1.01, 1];
    private static readonly int[] BiteTug = [-2, 6, 4, -2, 0];

    public void Paint(SKCanvas canvas, BookPictures pictures, BookLook look)
    {
        PaintDust(canvas, pictures, look);
        _ = canvas.Save();
        canvas.Translate(BookLayout.StageLeft, BookLayout.StageTop);
        switch (look.Part)
        {
            case BookPart.Drop:
                PaintDrop(canvas, pictures, look.Frame);
                break;
            case BookPart.Open:
                PaintOpen(canvas, pictures, look.Frame);
                break;
            case BookPart.Reading:
                Draw(canvas, pictures.Pages[look.Page], Left, Top);
                PaintCollar(canvas, pictures);
                break;
            case BookPart.Turn:
                PaintTurn(canvas, pictures, look);
                break;
            case BookPart.Close:
                PaintClose(canvas, pictures, look);
                break;
            case BookPart.Eaten:
                PaintEaten(canvas, pictures, look);
                break;
        }

        canvas.Restore();
    }

    private void PaintDust(SKCanvas canvas, BookPictures pictures, BookLook look)
    {
        int frame = look.Part switch
        {
            BookPart.Drop => look.Frame - settings.BookFallFrames,
            BookPart.Open => settings.BookSettleFrames + settings.BookWaitFrames + look.Frame,
            _ => -1,
        };

        if (frame >= 0 && frame < Math.Min(settings.BookDustFrames, pictures.Dust.Count))
        {
            SKImage dust = pictures.Dust[frame];
            canvas.DrawImage(dust, SKRect.Create(dust.Width, dust.Height), SKRect.Create(BookLayout.WindowWidth, BookLayout.WindowHeight), PixelArt);
        }
    }

    private void PaintDrop(SKCanvas canvas, BookPictures pictures, int frame)
    {
        if (frame < settings.BookFallFrames)
        {
            double done = frame / (double)settings.BookFallFrames;
            double height = 1 - ((0.3 * done) + (0.7 * done * done));
            double opacity = Math.Min(1, (frame + 1) / 4.0);
            PaintGroundShadow(canvas, height, opacity);
            PaintClosed(canvas, pictures, EyeHeight / (EyeHeight - (860 * height)), -0.42 * height, 0, opacity);
            return;
        }

        (double scale, double turn, int shake) = Slap[Math.Min(frame - settings.BookFallFrames, Slap.Length - 1)];
        if (scale > 1)
        {
            PaintGroundShadow(canvas, (scale - 1) * 1.2, 1);
        }

        PaintClosed(canvas, pictures, scale, turn, shake);
    }

    private void PaintOpen(SKCanvas canvas, BookPictures pictures, int frame)
    {
        if (frame < settings.BookOpenFrames)
        {
            double opened = EaseInOut((frame + 1) / (double)settings.BookOpenFrames);
            PaintLid(canvas, pictures, opened, 0, TabsOut(frame + 1, settings.BookOpenFrames, 0.4));
            return;
        }

        Draw(canvas, pictures.Pages[0], Left, Top);
        PaintCollar(canvas, pictures, CollarDrops[Math.Min(frame - settings.BookOpenFrames, CollarDrops.Length - 1)]);
    }

    private void PaintClose(SKCanvas canvas, BookPictures pictures, BookLook look)
    {
        int lidFrame = look.Frame - settings.BookCollarGoesFrames;
        if (lidFrame < 0)
        {
            Draw(canvas, pictures.Pages[look.Page], Left, Top);
            PaintCollar(canvas, pictures, CollarGoes[Math.Min(look.Frame, CollarGoes.Length - 1)]);
        }
        else if (lidFrame < settings.BookCloseFrames)
        {
            int left = settings.BookCloseFrames - lidFrame;
            double opened = EaseInOut(1 - Math.Pow(1 - (left / (double)settings.BookCloseFrames), 1.9));
            PaintLid(canvas, pictures, Math.Clamp(opened, 0, 1), look.Page, TabsOut(left, settings.BookCloseFrames, 0.35));
        }
        else
        {
            PaintClosed(canvas, pictures, LidLands[Math.Min(lidFrame - settings.BookCloseFrames, LidLands.Length - 1)], 0, 0);
        }
    }

    private void PaintTurn(SKCanvas canvas, BookPictures pictures, BookLook look)
    {
        IReadOnlyList<int> spreads = look.Spreads;
        int turns = spreads.Count - 1;
        bool forward = spreads[^1] > spreads[0];
        double[] done = [.. Enumerable.Range(0, turns).Select(turn => Math.Clamp((look.Frame + 1 - (turn * settings.BookTurnStaggerFrames)) / (double)settings.BookTurnFrames, 0, 1))];

        PaintPagesBelow(canvas, pictures, spreads, forward, done);

        IEnumerable<int> away = Enumerable.Range(0, turns).Where(turn => done[turn] < 0.5).Reverse();
        IEnumerable<int> over = Enumerable.Range(0, turns).Where(turn => done[turn] >= 0.5);
        foreach (int turn in away.Concat(over))
        {
            SheetSide right = PaperOf(pictures, forward ? spreads[turn] : spreads[turn + 1], isRight: true);
            SheetSide left = PaperOf(pictures, forward ? spreads[turn + 1] : spreads[turn], isRight: false);
            Swing(canvas, BendOf(done[turn], forward), PaperWidth, right, left, Left);
        }

        int swing = look.Frame < TagSwing.Length ? TagSwing[look.Frame] : 0;
        PaintCollar(canvas, pictures, tagX: forward ? -swing : swing);
    }

    private static Func<double, double> BendOf(double done, bool forward)
    {
        double turned = Math.PI * EaseInOut(done);
        double strength = Math.Min(1, Math.Min(done * 5, (1 - done) * 5));
        double bend = 1.5 * (1 - (2 * done)) * strength;
        return along =>
        {
            double angle = Math.Clamp(turned + (bend * (along - 0.35)), 0, Math.PI);
            return forward ? angle : Math.PI - angle;
        };
    }

    private static void PaintPagesBelow(SKCanvas canvas, BookPictures pictures, IReadOnlyList<int> spreads, bool forward, double[] done)
    {
        int from = spreads[0];
        int to = spreads[^1];
        double last = Math.PI * EaseInOut(done[^1]);
        double first = Math.PI * EaseInOut(done[0]);
        int direction = forward ? 1 : -1;
        double lastX = direction * Math.Cos(last);
        double firstX = direction * Math.Cos(first);

        using SKPaint layer = new();
        _ = canvas.SaveLayer(layer);
        canvas.Translate(Left, Top);
        DrawPart(canvas, pictures.Pages[forward ? from : to], 0, 0, Spine);
        DrawPart(canvas, pictures.Pages[forward ? to : from], Spine, Spine, TabsX - Spine);
        DrawPart(canvas, pictures.Pages[to], TabsX, TabsX, BookLayout.BookWidth - TabsX);
        if (Math.Sin(last) > 0.02)
        {
            PaintSheetShadow(canvas, lastX * PaperWidth, Math.Sin(last));
        }

        if (done.Length > 1 && Math.Sin(first) > 0.02 && firstX * lastX < 0)
        {
            PaintSheetShadow(canvas, firstX * PaperWidth, Math.Sin(first));
        }

        canvas.Restore();
    }

    private static void PaintSheetShadow(SKCanvas canvas, double x, double lift)
    {
        const int steps = 6;
        double reach = Math.Min(PaperWidth, Math.Abs(x) + (46 * lift));
        using SKPaint paint = new() { BlendMode = SKBlendMode.SrcATop, Color = PageShadow.WithAlpha(ToAlpha((0.20 * lift / steps) + (0.012 * lift))) };
        for (int i = 0; i < steps; i++)
        {
            int width = Even(reach * (1 - (i * 0.06)));
            canvas.DrawRect(SKRect.Create(x >= 0 ? Spine : Spine - width, PaperY, width, PaperHeight), paint);
        }
    }

    private static void PaintLid(SKCanvas canvas, BookPictures pictures, double opened, int page, double tabsOut)
    {
        int left = Even(LidLeftWhenClosed + ((Left - LidLeftWhenClosed) * opened));
        SKImage pages = pictures.Pages[page];
        DrawPart(canvas, pages, TabsXBehindTheLid, left + TabsXBehindTheLid - Even(TabsSlide * (1 - tabsOut)), BookLayout.BookWidth - TabsXBehindTheLid, Top);
        DrawPart(canvas, page == 0 ? pictures.ContentsWithoutTabs : pages, Spine, left + Spine, TabsXBehindTheLid - Spine, Top);

        double angle = Math.PI * opened;
        if (opened < 0.5)
        {
            using SKPaint shadow = new() { Color = LidShadow.WithAlpha(ToAlpha(0.42 * (1 - (opened * 1.6)))) };
            canvas.DrawRect(SKRect.Create(left + Spine, Top + PaperY, Even(Math.Min(PaperWidth, (330 * Math.Cos(angle)) + 40)), PaperHeight), shadow);
        }

        double width = LidWidth + ((HalfWidth - LidWidth) * opened);
        double height = LidHeight + ((432 - LidHeight) * opened);
        SheetSide outside = new(pictures.Lid, LidX, LidY, LidWidth, LidHeight, LidY, height);
        SheetSide inside = new(pages, Spine - HalfWidth, LidY, HalfWidth, HalfHeight, LidY, HalfHeight);
        Swing(canvas, _ => angle, width, outside, inside, left);
        if (Math.Abs(Math.Cos(angle)) < 0.08)
        {
            using SKPaint edge = new() { Color = LidEdge };
            canvas.DrawRect(SKRect.Create(left + Spine - 4, Top - 20, 8, 508), edge);
        }
    }

    private void PaintEaten(SKCanvas canvas, BookPictures pictures, BookLook look)
    {
        foreach (BookScrap scrap in look.Scraps)
        {
            int shrink = scrap.Age > scrap.GoneAtAge - 5 ? 2 : 0;
            using SKPaint paint = new() { Color = ScrapColours[scrap.Colour] };
            canvas.DrawRect(SKRect.Create(Even(scrap.X), Even(scrap.Y), Math.Max(2, scrap.Width - shrink), Math.Max(2, scrap.Height - shrink)), paint);
        }

        if (look.Bite is not { } bite)
        {
            PaintBitten(canvas, pictures, 0, 0, 0);
            return;
        }

        bool isTornOff = bite.Frame >= 1;
        if (bite.Number < BookLayout.Bites.Count || !isTornOff)
        {
            int side = BookLayout.Bites[bite.Number - 1].X < 188 ? -1 : 1;
            int tug = bite.Frame < BiteTug.Length ? BiteTug[bite.Frame] : 0;
            PaintBitten(canvas, pictures, isTornOff ? bite.Number : bite.Number - 1, side * tug, bite.Frame == 1 ? -2 : 0);
        }
        else
        {
            PaintLeftoverTag(canvas, pictures, bite.Frame - 1);
        }
    }

    private static void PaintBitten(SKCanvas canvas, BookPictures pictures, int bites, int x, int y)
    {
        if (bites == 0)
        {
            Draw(canvas, pictures.Cover, ClosedLeft + x, Top + y);
            return;
        }

        int column = (bites - 1) % EatenColumns;
        int row = (bites - 1) / EatenColumns;
        SKRect frame = SKRect.Create(column * ClosedWidth, row * BookHeight, ClosedWidth, BookHeight);
        canvas.DrawImage(pictures.Eaten, frame, SKRect.Create(ClosedLeft + x, Top + y, ClosedWidth, BookHeight), PixelArt);
    }

    private void PaintLeftoverTag(SKCanvas canvas, BookPictures pictures, int frame)
    {
        double opacity = Math.Clamp((settings.BookTagFrames - frame) / 7.0, 0, 1);
        Draw(canvas, pictures.Tag, ClosedLeft + 168, Top + 354, opacity);
    }

    private static void PaintCollar(SKCanvas canvas, BookPictures pictures, int y = 0, int tagX = 0)
    {
        _ = canvas.Save();
        if (y != 0)
        {
            canvas.ClipRect(SKRect.Create(-BookLayout.StageLeft, Top - 12, BookLayout.WindowWidth, BookLayout.WindowHeight));
        }

        Draw(canvas, pictures.Strap, Left + Spine - 10, Top + 8 + y);
        Draw(canvas, pictures.Tag, Left + Spine - 28 + tagX, Top + 128 + y);
        canvas.Restore();
    }

    private static void PaintClosed(SKCanvas canvas, BookPictures pictures, double scale, double turn, int shake, double opacity = 1)
    {
        _ = canvas.Save();
        canvas.Translate(ClosedLeft + 184 + shake, Top + 236);
        canvas.RotateRadians((float)turn);
        canvas.Scale((float)scale);
        Draw(canvas, pictures.Cover, -184, -236, opacity);
        canvas.Restore();
    }

    private static void PaintGroundShadow(SKCanvas canvas, double height, double opacity)
    {
        int x = Even(150 * height);
        int y = Even(190 * height);
        int layers = 1 + (int)Math.Round(5 * height);
        using SKPaint paint = new() { Color = GroundShadow.WithAlpha(ToAlpha((0.30 - (0.20 * height)) / layers * opacity)) };
        for (int i = 0; i < layers; i++)
        {
            int grow = (5 * (layers - 1)) - (10 * i);
            canvas.DrawRect(SKRect.Create(ClosedLeft + 16 + x - grow, Top + 20 + y - grow, 344 + (2 * grow), 436 + (2 * grow)), paint);
        }
    }

    private static SheetSide PaperOf(BookPictures pictures, int page, bool isRight)
    {
        return new SheetSide(pictures.Sheets[page], isRight ? Spine : Spine - PaperWidth, PaperY, PaperWidth, PaperHeight, PaperY, PaperHeight);
    }

    private static double TabsOut(int frame, int frames, double share)
    {
        return Math.Clamp((frame - (frames * 0.55)) / (frames * share), 0, 1);
    }

    private static double EaseInOut(double t)
    {
        return t < 0.5 ? 2 * t * t : 1 - (Math.Pow(2 - (2 * t), 2) / 2);
    }

    private static void Draw(SKCanvas canvas, SKImage picture, int x, int y, double opacity = 1)
    {
        using SKPaint paint = new() { Color = SKColors.White.WithAlpha(ToAlpha(opacity)) };
        canvas.DrawImage(picture, SKRect.Create(picture.Width, picture.Height), SKRect.Create(x, y, picture.Width, picture.Height), PixelArt, paint);
    }

    private static void DrawPart(SKCanvas canvas, SKImage page, int pictureX, int x, int width, int y = 0)
    {
        canvas.DrawImage(page, SKRect.Create(pictureX, 0, width, BookHeight), SKRect.Create(x, y, width, BookHeight), PixelArt);
    }
}
