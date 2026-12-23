using Core.Clothes;
using Core.Settings;

namespace Core.Shop;

public class ShopStall
{
    private readonly Wardrobe _wardrobe;
    private readonly Bones _bones;
    private readonly RondaSettings _settings;

    public ShopStall(Wardrobe wardrobe, Bones bones, RowPager pager, RondaSettings settings)
    {
        _wardrobe = wardrobe;
        _bones = bones;
        _settings = settings;
        Pager = pager;
        Pieces = [];
        Picked = ClothesCatalog.Pieces[0];
        Open(ClothesPart.Head);
    }

    public event Action? ShelfChanged;

    public event Action? PickedChanged;

    public RowPager Pager { get; }

    public ClothesPart Shelf { get; private set; }

    public IReadOnlyList<ClothesInfo> Pieces { get; private set; }

    public ClothesInfo Picked { get; private set; }

    public Offer Offer
    {
        get
        {
            if (_wardrobe.Owns(Picked.Piece))
            {
                return Offer.Yours;
            }

            return MissingBones == 0 ? Offer.Buy : Offer.CantAfford;
        }
    }

    public int MissingBones => Math.Max(0, PriceOf(Picked) - _bones.Count);

    public IReadOnlyList<ClothesItem> TriesOn =>
    [
        .. _wardrobe.Worn.Where(item => ClothesCatalog.Of(item.Piece).Part != Picked.Part),
        new ClothesItem(Picked.Piece, _wardrobe.ColourOf(Picked.Piece)),
    ];

    public int PriceOf(ClothesInfo info)
    {
        return _settings.ClothesPrices[info.Part];
    }

    public void Show(ClothesPart part)
    {
        if (part != Shelf)
        {
            Open(part);
            ShelfChanged?.Invoke();
        }
    }

    public void Pick(ClothesPiece piece)
    {
        if (piece != Picked.Piece && Pieces.FirstOrDefault(info => info.Piece == piece) is { } info)
        {
            Picked = info;
            PickedChanged?.Invoke();
        }
    }

    public void BuyOrWear()
    {
        if (Offer == Offer.Yours)
        {
            _wardrobe.PutOnOrTakeOff(Picked.Piece);
        }
        else if (_bones.TrySpend(PriceOf(Picked)))
        {
            _wardrobe.Receive(Picked.Piece);
        }
    }

    private void Open(ClothesPart part)
    {
        Shelf = ShopShelves.Of(part);
        Pieces = ShopShelves.PiecesOn(Shelf);
        Picked = Pieces.First(info => info.Part == part);
        Pager.Show(ClothesRow.ForShop(Shelf, Pieces.Count), withInView: Pieces.ToList().IndexOf(Picked));
    }
}
