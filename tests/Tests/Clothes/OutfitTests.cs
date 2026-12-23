using Core.Clothes;
using Core.Pet;

namespace Tests.Clothes;

public class OutfitTests
{
    private const string Clip = "idle_loop";

    private static readonly DogWindowDimensions Window = new(192, 192);
    private static readonly Coordinates Dog = new(400, 300);
    private static readonly ClothesItem Beanie = new(ClothesPiece.Beanie, ClothesColour.Charcoal);
    private static readonly ClothesItem Glasses = new(ClothesPiece.NewYearGlasses, ClothesColour.Gold);
    private static readonly ClothesItem Collar = new(ClothesPiece.Collar);
    private static readonly ClothesItem Boots = new(ClothesPiece.TrailBoots);
    private static readonly ClothesItem Box = new(ClothesPiece.Box);

    private static readonly ClothesOverlays Overlays = ClothesOverlays.Parse("""
        { "items": [
          { "piece": "Beanie", "file": "beanie.png", "rects": [[2, 1, 4, 3]], "clips": { "idle_loop": [0, 20, -2, -1, 0, 0] } },
          { "piece": "NewYearGlasses", "file": "glasses.png", "rects": [[0, 0, 8, 3]], "clips": { "idle_loop": [0, 22, 28, 0, 22, 28] },
            "right": { "file": "glasses_right.png", "rects": [[0, 0, 8, 3]], "clips": { "idle_loop": [0, 22, 28, 0, 22, 28] } } },
          { "piece": "Collar", "file": "collar.png", "rects": [[0, 0, 5, 5]], "clips": { "idle_loop": [0, 30, 40, 0, 30, 40] } },
          { "piece": "Box", "file": "box.png", "rects": [[0, 0, 5, 5]], "clips": { "idle_loop": [0, 40, 40, 0, 40, 40] } },
          { "piece": "TrailBoots", "file": "boots.png", "rects": [[0, 0, 5, 5]], "clips": { "idle_loop": [0, 30, 88, 0, 30, 88] } }
        ] }
        """);

    private static readonly PictureShape BeanieShape = new(8, [.. Enumerable.Range(0, 8 * 6).Select(at => at != (1 * 8) + 2)]);

    private static Outfit Wearing(int frame, Facing facing, params ClothesItem[] items) => Outfit.On(Clip, frame, facing, items, Overlays);

    private static bool Catches(Outfit outfit, int column, int row, Facing facing = Facing.Left)
    {
        Coordinates cursor = new(Dog.X + (2 * column), Dog.Y + (2 * row));
        return outfit.CatchesMouse(cursor, Dog, Window, facing, _ => BeanieShape);
    }

    [Fact]
    public void DrawsHisPawsFirstAndHisHeadLastWhateverTheOrderHePutThemOn()
    {
        Outfit outfit = Wearing(0, Facing.Left, Beanie, Box, Glasses, Boots, Collar);

        Assert.Equal([Boots, Box, Collar, Glasses, Beanie], outfit.Pieces.Select(piece => piece.Item));
    }

    [Fact]
    public void LeavesOutPiecesThatDoNotShowOnTheFrame()
    {
        Assert.Equal([Collar], Wearing(1, Facing.Left, Beanie, Collar).Pieces.Select(piece => piece.Item));
        Assert.Empty(Outfit.On("brand_new_clip", 0, Facing.Left, [Beanie], Overlays).Pieces);
        Assert.Empty(Wearing(0, Facing.Left).Pieces);
    }

    [Fact]
    public void UsesTheBackToFrontGlassesFacingRight()
    {
        Assert.Equal("glasses.png", Wearing(0, Facing.Left, Glasses).Pieces[0].Picture.File);
        Assert.Equal("glasses_right.png", Wearing(0, Facing.Right, Glasses).Pieces[0].Picture.File);
    }

    [Fact]
    public void AClickOnHisHatIsAClickOnHimEvenAboveHisFrame()
    {
        Outfit outfit = Wearing(0, Facing.Left, Beanie);

        Assert.True(Catches(outfit, 21, -2));
        Assert.True(Catches(outfit, 23, 0));
        Assert.False(Catches(outfit, 24, 0));
        Assert.False(Catches(outfit, 21, 1));
        Assert.False(Catches(outfit, 21, -3));
    }

    [Fact]
    public void AClickThroughASeeThroughPixelIsNotOnTheHat()
    {
        Assert.False(Catches(Wearing(0, Facing.Left, Beanie), 20, -2));
    }

    [Fact]
    public void AClickOnHisHatFollowsHimWhenHeFacesRight()
    {
        Outfit outfit = Wearing(0, Facing.Right, Beanie);

        Assert.True(Catches(outfit, 95 - 21, -2, Facing.Right));
        Assert.False(Catches(outfit, 21, -2, Facing.Right));
    }
}
