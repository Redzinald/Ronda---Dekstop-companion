using Core.Animation;
using Core.Clothes;
using Core.Ground;
using Core.Pet;
using Core.Sound;
using Core.Tricks;

using Tests.Pet;

namespace Tests.Tricks;

public class KissShowTests
{
    private const int CloseUpFrame = 40;
    private const int LastDogFrame = 107;
    private const double Precision = 0.001;

    private static readonly MonitorBounds Hd = new(0, 0, 1920, 1080);
    private static readonly MonitorBounds Wide = new(1920, 0, 1920 + 2560, 1080);

    private static KissShow Show => KissFile.Show;

    [Theory]
    [InlineData(ClipNames.KissTurn, 5, null)]
    [InlineData(ClipNames.KissShow, 0, 0)]
    [InlineData(ClipNames.KissShow, 107, 107)]
    [InlineData(ClipNames.KissWag, 0, 108)]
    [InlineData(ClipNames.KissWag, 61, 169)]
    [InlineData(ClipNames.KissWag, 62, null)]
    [InlineData(ClipNames.IdleLoop, 0, null)]
    public void GoesOnOverHisWagUntilItsLastFrame(string clip, int clipFrame, int? frame)
    {
        Assert.Equal(frame, Show.FrameOf(clip, clipFrame));
        Assert.Equal(108, Show.Clips[ClipNames.KissShow].Frames);
        Assert.Equal(16, Show.Clips[ClipNames.KissShow].Fps);
    }

    [Theory]
    [InlineData(Facing.Left, 51)]
    [InlineData(Facing.Right, 45)]
    public void StandsExactlyWhereHeStoodWhenItIsNotNear(Facing facing, int pawsColumn)
    {
        foreach (MonitorBounds monitor in new[] { Hd, Wide })
        {
            Coordinates dog = new(monitor.Left + 700, 846);

            KissDraw body = DrawsAt(LastDogFrame, monitor, facing, dog)[0];

            double paws = 700 + (2 * pawsColumn);
            double fromPaws = (461 - 480) * 2;
            double left = facing == Facing.Left ? paws + fromPaws : paws - fromPaws - body.Width;
            Assert.NotEqual(0, body.Width);
            Assert.Equal(body.SourceWidth * 2, body.Width, Precision);
            Assert.InRange(body.X, left - 20, left + 20);
            Assert.InRange(body.Y + body.Height, 846 + 186 - 40, 846 + 186 + 2);
        }
    }

    [Theory]
    [InlineData(0, 1920, 1080, 2, 0, 0)]
    [InlineData(1920, 2560, 1080, 2.6667, 0, -180)]
    public void FillsTheMonitorWhenItIsNear(int monitorLeft, int width, int height, double scale, double left, double top)
    {
        MonitorBounds monitor = new(monitorLeft, 0, monitorLeft + width, height);

        IReadOnlyList<KissDraw> near = DrawsAt(CloseUpFrame, monitor, Facing.Left, new Coordinates(monitorLeft + 30, 846));
        IReadOnlyList<KissDraw> elsewhere = DrawsAt(CloseUpFrame, monitor, Facing.Left, new Coordinates(monitorLeft + 900, 846));

        Assert.Equal(near, elsewhere);
        Assert.All(near, draw =>
        {
            Assert.Equal(5 * scale, draw.Width / draw.SourceWidth, Precision);
            double column = (draw.X - left) / (5 * scale);
            double row = (draw.Y - top) / (5 * scale);
            Assert.Equal(Math.Round(column), column, 0.01);
            Assert.Equal(Math.Round(row), row, 0.01);
        });
    }

    [Fact]
    public void TheGlassCoversTheMonitorEvenOnceHeIsBack()
    {
        KissDraw glass = Assert.Single(DrawsAt(110, Hd, Facing.Left, new Coordinates(700, 846)), draw => draw.Picture.File == "kiss/glass.png");

        Assert.Equal(10, glass.Width / glass.SourceWidth, Precision);
    }

    [Fact]
    public void MirrorsEverythingFacingRight()
    {
        IReadOnlyList<KissDraw> left = DrawsAt(CloseUpFrame, Hd, Facing.Left, new Coordinates(700, 846));
        IReadOnlyList<KissDraw> right = DrawsAt(CloseUpFrame, Hd, Facing.Right, new Coordinates(700, 846));

        Assert.Equal(left.Count, right.Count);
        foreach ((KissDraw one, KissDraw other) in left.Zip(right))
        {
            Assert.False(one.IsMirrored);
            Assert.True(other.IsMirrored);
            Assert.Equal(1920 - one.X - one.Width, other.X, Precision);
            Assert.Equal(one.Y, other.Y, Precision);
        }
    }

    [Fact]
    public void DrawsTheClothesOverHimInTheirOrder()
    {
        ClothesItem beanie = new(ClothesPiece.Beanie, ClothesColour.Charcoal);
        ClothesItem scarf = new(ClothesPiece.Scarf, ClothesColour.Charcoal);
        List<string> files = [.. DrawsAt(0, Hd, Facing.Left, new Coordinates(700, 846), beanie, scarf).Select(draw => draw.Picture.File)];

        Assert.Equal("kiss/dog.png", files[0]);
        Assert.True(files.LastIndexOf("kiss/clothes/scarf.png") < files.LastIndexOf("kiss/clothes/beanie.png"));
        Assert.True(files.LastIndexOf("kiss/dog.png") < files.LastIndexOf("kiss/clothes/beanie.png"));
    }

    [Theory]
    [InlineData(Facing.Left, "kiss/clothes/glasses.png")]
    [InlineData(Facing.Right, "kiss/clothes/glasses_right.png")]
    public void WritingIsNeverMirrored(Facing facing, string file)
    {
        ClothesItem glasses = new(ClothesPiece.NewYearGlasses);

        Assert.Contains(DrawsAt(CloseUpFrame, Hd, facing, new Coordinates(700, 846), glasses), draw => draw.Picture.File == file);
        Assert.Contains(new KissPicture(file, glasses), Show.PicturesFor([glasses], facing));
    }

    [Fact]
    public void EveryFrameCanBeDrawnInEveryPiece()
    {
        foreach (ClothesInfo info in ClothesCatalog.Pieces)
        {
            ClothesItem item = new(info.Piece, info.Colours[0]);
            Assert.Equal(5, Show.PicturesFor([item], Facing.Left).Count);
            for (int frame = 0; frame < Show.Frames; frame++)
            {
                Assert.All(DrawsAt(frame, Hd, Facing.Right, new Coordinates(700, 846), item), draw => Assert.True(draw.Width > 0 && draw.Height > 0));
            }
        }
    }

    [Fact]
    public void ItsSoundsPlayWithItsFrames()
    {
        SoundCatalog sounds = SoundCatalog.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Sound", "sounds.json"))).With(Show.Cues);

        Assert.Equal("lick_big", sounds.CueAt(ClipNames.KissShow, 33)?.Sound);
        Assert.Equal("happy_bark", sounds.CueAt(ClipNames.KissWag, 1)?.Sound);
        Assert.Null(sounds.CueAt(ClipNames.KissWag, 33));
        Assert.All(Show.Cues.Values.SelectMany(cues => cues), cue => Assert.NotEmpty(sounds.FilesOf(cue.Sound)));
    }

    private static IReadOnlyList<KissDraw> DrawsAt(int frame, MonitorBounds monitor, Facing facing, Coordinates dog, params IReadOnlyList<ClothesItem> worn)
    {
        return Show.DrawsAt(frame, worn, new KissPlace(monitor, dog, DogAtTwoTimes.Window, facing));
    }
}
