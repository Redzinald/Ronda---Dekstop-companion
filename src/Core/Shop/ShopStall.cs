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
        wardrobe.Changed += TakeOwnedOffTheShelf;
    }

    public event Action? ShelfChanged;

    public event Action? PickedChanged;

    public event Action<IReadOnlyList<ClothesItem>>? Bought;

    public RowPager Pager { get; }

    public ClothesPart? Shelf { get; private set; }

    public bool ShowsCostumes => Shelf is null;

    public IReadOnlyList<ClothesInfo> Pieces => Shelf is { } shelf ? ShopShelves.PiecesOn(shelf).Where(info => !_wardrobe.Owns(info.Piece)).OrderBy(PriceOf).ToList() : [];

    public IReadOnlyList<Costume> Costumes => ShowsCostumes ? ClothesCatalog.Costumes.Where(costume => !_wardrobe.Owns(costume)).OrderBy(PriceOf).ToList() : [];

    public bool IsSoldOut => Pager.Row.Count == 0;

    public bool HasPicked => Picked is not null || PickedCostume is not null;

    public ClothesInfo? Picked { get; private set; }

    public Costume? PickedCostume { get; private set; }

    public bool WearsPicked => PickedCostume is { } costume ? _wardrobe.Wears(costume) : Picked is { } info && _wardrobe.Wears(info.Piece);

    public Offer Offer
    {
        get
        {
            if (MissingItems.Count == 0)
            {
                return Offer.Yours;
            }

            return MissingBones == 0 ? Offer.Buy : Offer.CantAfford;
        }
    }

    public int Price => PickedCostume is { } costume ? PriceOf(costume) : PriceOf(MissingItems.Select(item => item.Piece));

    public int MissingBones => Math.Max(0, Price - _bones.Count);

    public IReadOnlyList<ClothesItem> TriesOn
    {
        get
        {
            if (Picked is not { } info)
            {
                return PickedCostume?.Items ?? _wardrobe.Worn;
            }

            return
            [
                .. _wardrobe.Worn.Where(item => ClothesCatalog.Of(item.Piece).Part != info.Part),
                new ClothesItem(info.Piece, _wardrobe.ColourOf(info.Piece)),
            ];
        }
    }

    private IReadOnlyList<ClothesItem> PickedItems => PickedCostume?.Items ?? (Picked is { } info ? [new ClothesItem(info.Piece, _wardrobe.ColourOf(info.Piece))] : []);

    private List<ClothesItem> MissingItems => PickedItems.Where(item => !_wardrobe.Owns(item.Piece)).ToList();

    public int PriceOf(ClothesInfo info)
    {
        return _settings.ClothesPrices[info.Piece];
    }

    public int PriceOf(Costume costume)
    {
        IReadOnlyList<ClothesPiece> missing = _wardrobe.MissingFrom(costume.Pieces);
        double share = missing.Count > 1 ? 1 - _settings.CostumeDiscount : 1;
        return (int)Math.Round(PriceOf(missing) * share, MidpointRounding.AwayFromZero);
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
        if (!HasPicked)
        {
            return;
        }

        if (Offer == Offer.Yours)
        {
            PutOnOrTakeOff();
            return;
        }

        List<ClothesItem> bought = MissingItems;
        if (_bones.TrySpend(Price))
        {
            _wardrobe.Receive([.. bought.Select(item => item.Piece)]);
            Bought?.Invoke(bought);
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
        List<ClothesInfo> pieces = [.. Pieces];
        int first = part == Shelf ? 0 : Math.Max(0, pieces.FindIndex(info => info.Part == part));
        Picked = pieces.ElementAtOrDefault(first);
        PickedCostume = null;
        Pager.Show(NewRow(), withInView: first);
    }

    private void OpenCostumes()
    {
        Shelf = null;
        Picked = null;
        PickedCostume = Costumes is [var first, ..] ? first : null;
        Pager.Show(NewRow());
    }

    private void TakeOwnedOffTheShelf()
    {
        ClothesRow row = NewRow();
        if (row != Pager.Row)
        {
            Pager.KeepPlaceIn(row);
            ShelfChanged?.Invoke();
        }
    }

    private ClothesRow NewRow()
    {
        return Shelf is { } shelf ? ClothesRow.ForShop(shelf, Pieces.Count) : ClothesRow.ForCostumes(Costumes.Count);
    }
}
