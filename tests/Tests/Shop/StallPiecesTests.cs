using Core.Clothes;
using Core.Menu;
using Core.Shop;

using Tests.Tricks;

namespace Tests.Shop;

public class StallPiecesTests
{
    private const int Visits = 200;

    private readonly Wardrobe _wardrobe;
    private readonly MenuNavigation _navigation;
    private readonly StallPieces _pieces;

    public StallPiecesTests()
    {
        TrickScene scene = new();
        _wardrobe = new Wardrobe(scene.Store, scene.Settings);
        _navigation = new MenuNavigation(scene.Menu);
        _pieces = new StallPieces(_wardrobe, _navigation, new Random(1));
    }

    [Fact]
    public void ShowsEveryPieceHeDoesNotOwnInItsSpotAndNoOther()
    {
        HashSet<ClothesPiece> left = [];
        HashSet<ClothesPiece> middle = [];
        HashSet<ClothesPiece> right = [];
        for (int i = 0; i < Visits; i++)
        {
            ComeBack();
            _ = left.Add(_pieces.Left!.Info.Piece);
            _ = middle.Add(_pieces.Middle!.Info.Piece);
            _ = right.Add(_pieces.Right!.Info.Piece);
        }

        Assert.Equal(NotHis(ClothesPart.Neck, ClothesPart.Paws), left.Order());
        Assert.Equal(NotHis(ClothesPart.Body), middle.Order());
        Assert.Equal(NotHis(ClothesPart.Head, ClothesPart.Face), right.Order());
    }

    [Fact]
    public void NeverShowsTheSamePieceTwiceInARow()
    {
        ComeBack();
        for (int i = 0; i < Visits; i++)
        {
            (StallPiece? left, StallPiece? middle, StallPiece? right) = (_pieces.Left, _pieces.Middle, _pieces.Right);
            ComeBack();
            Assert.NotEqual(left, _pieces.Left);
            Assert.NotEqual(middle, _pieces.Middle);
            Assert.NotEqual(right, _pieces.Right);
        }
    }

    [Fact]
    public void KeepsShowingTheOnlyPieceLeft()
    {
        _wardrobe.Receive([.. Enum.GetValues<ClothesPiece>().Where(piece => piece != ClothesPiece.HotDog)]);

        for (int i = 0; i < 5; i++)
        {
            ComeBack();
            Assert.Equal(ClothesPiece.HotDog, _pieces.Middle!.Info.Piece);
        }
    }

    [Fact]
    public void ShowsAnyPieceOnceHeOwnsThemAll()
    {
        _wardrobe.Receive(Enum.GetValues<ClothesPiece>());

        HashSet<ClothesPiece> middle = [];
        for (int i = 0; i < Visits; i++)
        {
            ComeBack();
            _ = middle.Add(_pieces.Middle!.Info.Piece);
        }

        Assert.Equal(ClothesCatalog.Pieces.Count(info => info.Part == ClothesPart.Body), middle.Count);
    }

    [Fact]
    public void PicksNewOnesOnlyWhenTheFrontPageShows()
    {
        int changes = 0;
        _pieces.Changed += () => changes++;
        Assert.Empty(_pieces.FromBackToFront);

        _navigation.Show(ShopPage.Clothing);
        Assert.Equal(0, changes);

        _navigation.Show(MenuTab.Shop);
        _navigation.Show(MenuTab.Shop);
        _navigation.Show(OptionsPage.Skin);
        Assert.Equal(1, changes);

        _navigation.Show(ShopPage.Clothing);
        _navigation.Show(MenuTab.Shop);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void TheBodyCoversTheOthersButNotFacePiecesTheCollarAndTheBowTies()
    {
        ClothesPiece[] over = [ClothesPiece.Visor, ClothesPiece.NewYearGlasses, ClothesPiece.SixSevenGlasses, ClothesPiece.Collar, ClothesPiece.BowTie, ClothesPiece.TuxedoBowTie];
        _wardrobe.Receive(Enum.GetValues<ClothesPiece>());

        for (int i = 0; i < Visits; i++)
        {
            ComeBack();
            List<StallPiece> drawn = [.. _pieces.FromBackToFront];
            int body = drawn.IndexOf(_pieces.Middle!);
            Assert.Equal(3, drawn.Count);
            Assert.All(
                [_pieces.Left!, _pieces.Right!],
                piece => Assert.Equal(over.Contains(piece.Info.Piece), drawn.IndexOf(piece) > body));
        }
    }

    private void ComeBack()
    {
        _navigation.Show(MenuTab.Interactives);
        _navigation.Show(MenuTab.Shop);
    }

    private IEnumerable<ClothesPiece> NotHis(params ClothesPart[] parts)
    {
        return ClothesCatalog.Pieces
            .Where(info => parts.Contains(info.Part) && !_wardrobe.Owns(info.Piece))
            .Select(info => info.Piece)
            .Order();
    }
}
