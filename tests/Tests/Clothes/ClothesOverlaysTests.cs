using System.Text.Json;

using Core.Clothes;

namespace Tests.Clothes;

public class ClothesOverlaysTests
{
    private static readonly string RealFile = Path.Combine(AppContext.BaseDirectory, "Clothes", "wear.json");
    private static readonly string RealAnimation = Path.Combine(AppContext.BaseDirectory, "Animation", "ronda_anim.json");

    private const string TwoPieces = """
        { "items": [
          { "key": "beanie", "piece": "Beanie", "slot": "head", "file": "clothes/beanie.png",
            "rects": [[0, 0, 10, 6], [10, 0, 12, 7]],
            "clips": { "idle_loop": [0, 20, -4, -1, 0, 0, 1, 19, -5] },
            "colours": [{ "colour": "Mustard", "label": "Mustard", "swatch": "#efb92f", "swap": [] },
                        { "colour": "Charcoal", "label": "Charcoal", "swatch": "#646a73", "swap": [[15710511, 6580851]] }] },
          { "key": "glasses", "piece": "NewYearGlasses", "slot": "face", "file": "clothes/glasses.png",
            "rects": [[0, 0, 8, 3]], "clips": { "idle_loop": [0, 22, 28, 0, 22, 28, 0, 22, 28] },
            "right": { "file": "clothes/glasses_right.png", "rects": [[0, 0, 8, 3]], "clips": { "idle_loop": [0, 22, 28, 0, 22, 28, 0, 22, 28] } } },
          { "key": "santahat", "piece": "SantaHat", "slot": "head", "file": "clothes/santahat.png",
            "rects": [[0, 0, 9, 9]], "clips": { "idle_loop": [0, 18, -6, 0, 18, -6, 0, 18, -6] } }
        ] }
        """;

    [Fact]
    public void PlacesEachFramesPictureInHisFrameEvenOutsideIt()
    {
        ClothesOverlays overlays = ClothesOverlays.Parse(TwoPieces);

        Assert.Equal(new ClothesOverlayPiece("clothes/beanie.png", 0, 0, 10, 6, 20, -4), overlays.PieceOf(ClothesPiece.Beanie, "idle_loop", 0, facingRight: false));
        Assert.Equal(new ClothesOverlayPiece("clothes/beanie.png", 10, 0, 12, 7, 19, -5), overlays.PieceOf(ClothesPiece.Beanie, "idle_loop", 2, facingRight: false));
    }

    [Fact]
    public void ShowsNothingOnAFrameWithoutAPicture()
    {
        ClothesOverlays overlays = ClothesOverlays.Parse(TwoPieces);

        Assert.Null(overlays.PieceOf(ClothesPiece.Beanie, "idle_loop", 1, facingRight: false));
    }

    [Fact]
    public void ShowsNothingOnAClipTheClothesWereNotBuiltFor()
    {
        ClothesOverlays overlays = ClothesOverlays.Parse(TwoPieces);

        Assert.Null(overlays.PieceOf(ClothesPiece.Beanie, "brand_new_clip", 0, facingRight: false));
        Assert.Null(overlays.PieceOf(ClothesPiece.Collar, "idle_loop", 0, facingRight: false));
        Assert.False(overlays.Has(ClothesPiece.Collar));
    }

    [Fact]
    public void UsesTheFacingRightPicturesOnlyForPiecesThatHaveThem()
    {
        ClothesOverlays overlays = ClothesOverlays.Parse(TwoPieces);

        Assert.Equal("clothes/glasses_right.png", overlays.PieceOf(ClothesPiece.NewYearGlasses, "idle_loop", 0, facingRight: true)!.File);
        Assert.Equal("clothes/glasses.png", overlays.PieceOf(ClothesPiece.NewYearGlasses, "idle_loop", 0, facingRight: false)!.File);
        Assert.Equal("clothes/beanie.png", overlays.PieceOf(ClothesPiece.Beanie, "idle_loop", 0, facingRight: true)!.File);
    }

    [Fact]
    public void SwapsColoursOnlyForTheOtherColours()
    {
        ClothesOverlays overlays = ClothesOverlays.Parse(TwoPieces);

        Assert.Empty(overlays.ColourSwapOf(new ClothesItem(ClothesPiece.Beanie, ClothesColour.Mustard)));
        Assert.Equal(0x646A73, overlays.ColourSwapOf(new ClothesItem(ClothesPiece.Beanie, ClothesColour.Charcoal))[0xEFB92F]);
        Assert.Empty(overlays.ColourSwapOf(new ClothesItem(ClothesPiece.NewYearGlasses)));
    }

    [Fact]
    public void LeavesOutPicturesForPiecesTheAppDoesNotKnow()
    {
        ClothesOverlays overlays = ClothesOverlays.Parse(TwoPieces);

        Assert.True(overlays.Has(ClothesPiece.Beanie));
        Assert.True(overlays.Has(ClothesPiece.NewYearGlasses));
    }

    [Fact]
    public void DrawsThePawsFirstAndTheHeadLast()
    {
        Assert.Equal([ClothesPart.Paws, ClothesPart.Body, ClothesPart.Neck, ClothesPart.Face, ClothesPart.Head], ClothesOverlays.DrawOrder);
    }

    [Fact]
    public void HasEveryFrameOfEveryClipForEveryPieceInTheCatalog()
    {
        ClothesOverlays overlays = ClothesOverlays.Parse(File.ReadAllText(RealFile));
        using JsonDocument wear = JsonDocument.Parse(File.ReadAllText(RealFile));
        using JsonDocument animation = JsonDocument.Parse(File.ReadAllText(RealAnimation));
        Dictionary<string, JsonElement> items = wear.RootElement.GetProperty("items").EnumerateArray().ToDictionary(item => item.GetProperty("piece").GetString()!);

        foreach (ClothesInfo info in ClothesCatalog.Pieces)
        {
            Assert.True(overlays.Has(info.Piece), $"{info.Piece} has no pictures");
            JsonElement item = items[info.Piece.ToString()];
            int pictures = item.GetProperty("rects").GetArrayLength();
            foreach (JsonProperty clip in animation.RootElement.GetProperty("clips").EnumerateObject())
            {
                int frames = clip.Value.GetProperty("frames").GetInt32();
                JsonElement values = item.GetProperty("clips").GetProperty(clip.Name);
                Assert.Equal(frames * 3, values.GetArrayLength());
                for (int frame = 0; frame < frames; frame++)
                {
                    Assert.InRange(values[frame * 3].GetInt32(), -1, pictures - 1);
                }
            }
        }
    }

    [Fact]
    public void HasAColourSwapForEveryColourButTheFirst()
    {
        ClothesOverlays overlays = ClothesOverlays.Parse(File.ReadAllText(RealFile));

        foreach (ClothesInfo info in ClothesCatalog.Pieces)
        {
            Assert.Empty(overlays.ColourSwapOf(new ClothesItem(info.Piece, info.Colours[0])));
            foreach (ClothesColour colour in info.Colours.Skip(1))
            {
                Assert.NotEmpty(overlays.ColourSwapOf(new ClothesItem(info.Piece, colour)));
            }
        }
    }

    [Fact]
    public void TheSixSevenGlassesHaveTheirOwnPictureFacingRight()
    {
        ClothesOverlays overlays = ClothesOverlays.Parse(File.ReadAllText(RealFile));

        Assert.Equal("clothes/sixseven_right.png", overlays.PieceOf(ClothesPiece.SixSevenGlasses, "idle_loop", 0, facingRight: true)!.File);
        Assert.Equal("clothes/sixseven.png", overlays.PieceOf(ClothesPiece.SixSevenGlasses, "idle_loop", 0, facingRight: false)!.File);
    }

    [Fact]
    public void ShowsTheCollarOnHimWhenHeStands()
    {
        ClothesOverlays overlays = ClothesOverlays.Parse(File.ReadAllText(RealFile));

        ClothesOverlayPiece collar = overlays.PieceOf(ClothesPiece.Collar, "idle_loop", 0, facingRight: false)!;
        Assert.Equal("clothes/collar.png", collar.File);
        Assert.InRange(collar.X, 0, 96 - collar.Width);
        Assert.InRange(collar.Y, 0, 96 - collar.Height);
        Assert.Equal("clothes/glasses_right.png", overlays.PieceOf(ClothesPiece.NewYearGlasses, "idle_loop", 0, facingRight: true)!.File);
    }
}
