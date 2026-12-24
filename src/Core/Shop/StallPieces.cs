using Core.Clothes;
using Core.Menu;

namespace Core.Shop;

public class StallPieces
{
    private readonly Wardrobe _wardrobe;
    private readonly MenuNavigation _navigation;
    private readonly Random _random;
    private bool _isShown;

    public StallPieces(Wardrobe wardrobe, MenuNavigation navigation, Random random)
    {
        _wardrobe = wardrobe;
        _navigation = navigation;
        _random = random;
        navigation.Changed += PickNewOnesWhenTheFrontShows;
    }

    public event Action? Changed;

    public StallPiece? Left { get; private set; }

    public StallPiece? Middle { get; private set; }

    public StallPiece? Right { get; private set; }

    public IReadOnlyList<StallPiece> FromBackToFront
    {
        get
        {
            List<StallPiece> beside = [.. new[] { Left, Right }.OfType<StallPiece>()];
            return
            [
                .. beside.Where(piece => !piece.GoesOverTheBody),
                .. new[] { Middle }.OfType<StallPiece>(),
                .. beside.Where(piece => piece.GoesOverTheBody),
            ];
        }
    }

    private void PickNewOnesWhenTheFrontShows()
    {
        bool wasShown = _isShown;
        _isShown = _navigation.ShowsShopFront;
        if (_isShown && !wasShown)
        {
            Left = Pick(StallSpot.Left, Left, ClothesPart.Neck, ClothesPart.Paws);
            Middle = Pick(StallSpot.Middle, Middle, ClothesPart.Body);
            Right = Pick(StallSpot.Right, Right, ClothesPart.Head, ClothesPart.Face);
            Changed?.Invoke();
        }
    }

    private StallPiece Pick(StallSpot spot, StallPiece? before, params ClothesPart[] parts)
    {
        List<ClothesInfo> all = [.. ClothesCatalog.Pieces.Where(info => parts.Contains(info.Part))];
        List<ClothesInfo> notHis = [.. all.Where(info => !_wardrobe.Owns(info.Piece))];
        List<ClothesInfo> choices = notHis.Count > 0 ? notHis : all;
        List<ClothesInfo> others = [.. choices.Where(info => info != before?.Info)];
        List<ClothesInfo> from = others.Count > 0 ? others : choices;
        return new StallPiece(spot, from[_random.Next(from.Count)]);
    }
}
