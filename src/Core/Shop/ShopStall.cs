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
        Open(ClothesPart.Head);
    }

    public event Action? ShelfChanged;

    public event Action? PickedChanged;

    public RowPager Pager { get; }

    public ClothesPart? Shelf { get; private set; }

    public bool ShowsCostumes => Shelf is null;

    public IReadOnlyList<ClothesInfo> Pieces => Shelf is { } shelf ? ShopShelves.PiecesOn(shelf) : [];

    public IReadOnlyList<Costume> Costumes => ShowsCostumes ? ClothesCatalog.Costumes : [];

    public ClothesInfo? Picked { get; private set; }

    public Costume? PickedCostume { get; private set; }

    public bool WearsPicked => PickedCostume is { } costume ? _wardrobe.Wears(costume) : Picked is { } info && _wardrobe.Wears(info.Piece);

    public Offer Offer
    {
        get
        {
            if (MissingPieces.Count == 0)
            {
                return Offer.Yours;
            }

            return MissingBones == 0 ? Offer.Buy : Offer.CantAfford;
        }
    }

    public int Price => PriceOf(MissingPieces);

    public int MissingBones => Math.Max(0, Price - _bones.Count);

    public IReadOnlyList<ClothesItem> TriesOn
    {
        get
        {
            if (Picked is not { } info)
            {
                return PickedCostume?.Items ?? [];
            }

            return
            [
                .. _wardrobe.Worn.Where(item => ClothesCatalog.Of(item.Piece).Part != info.Part),
                new ClothesItem(info.Piece, _wardrobe.ColourOf(info.Piece)),
            ];
        }
    }

    private IReadOnlyList<ClothesPiece> MissingPieces => _wardrobe.MissingFrom(PickedCostume?.Pieces ?? (Picked is { } info ? [info.Piece] : []));

    public int PriceOf(ClothesInfo info)
    {
        return _settings.ClothesPrices[info.Part];
    }

    public int PriceOf(Costume costume)
    {
        return PriceOf(_wardrobe.MissingFrom(costume.Pieces));
    }

    public void Show(ClothesPart part)
    {
        if (part != Shelf)
        {
            Open(part);
            ShelfChanged?.Invoke();
        }
    }

    public void ShowCostumes()
    {
        if (!ShowsCostumes)
        {
            OpenCostumes();
            ShelfChanged?.Invoke();
        }
    }

    public void Pick(ClothesPiece piece)
    {
        if (piece != Picked?.Piece && Pieces.FirstOrDefault(info => info.Piece == piece) is { } info)
        {
            Picked = info;
            PickedChanged?.Invoke();
        }
    }

    public void Pick(Costume costume)
    {
        if (costume != PickedCostume && Costumes.Contains(costume))
        {
            PickedCostume = costume;
            PickedChanged?.Invoke();
        }
    }

    public void BuyOrWear()
    {
        if (Offer == Offer.Yours)
        {
            PutOnOrTakeOff();
        }
        else if (_bones.TrySpend(Price))
        {
            _wardrobe.Receive(MissingPieces);
        }
    }

    private int PriceOf(IEnumerable<ClothesPiece> pieces)
    {
        return pieces.Sum(piece => PriceOf(ClothesCatalog.Of(piece)));
    }

    private void PutOnOrTakeOff()
    {
        if (Picked is { } info)
        {
            _wardrobe.PutOnOrTakeOff(info.Piece);
        }
        else if (WearsPicked)
        {
            _wardrobe.TakeAllOff();
        }
        else if (PickedCostume is { } costume)
        {
            _wardrobe.PutOn(costume);
        }
    }

    private void Open(ClothesPart part)
    {
        Shelf = ShopShelves.Of(part);
        Picked = Pieces.First(info => info.Part == part);
        PickedCostume = null;
        Pager.Show(ClothesRow.ForShop(ShopShelves.Of(part), Pieces.Count), withInView: Pieces.ToList().IndexOf(Picked));
    }

    private void OpenCostumes()
    {
        Shelf = null;
        Picked = null;
        PickedCostume = Costumes[0];
        Pager.Show(ClothesRow.ForCostumes(Costumes.Count));
    }
}
