namespace Core.Clothes;

public class ClothesBrowser
{
    private readonly Wardrobe _wardrobe;

    public ClothesBrowser(Wardrobe wardrobe, RowPager pager)
    {
        _wardrobe = wardrobe;
        Pager = pager;
        Pager.Show(NewRow());
        wardrobe.Changed += AddNewClothes;
    }

    public event Action? RowChanged;

    public RowPager Pager { get; }

    public ClothesPart? Part { get; private set; } = ClothesPart.Head;

    public bool ShowsCostumes => Part is null;

    public IReadOnlyList<ClothesInfo> Pieces => Part is { } part ? _wardrobe.OwnedFor(part) : [];

    public IReadOnlyList<Costume> Costumes => ShowsCostumes ? _wardrobe.OwnedCostumes() : [];

    public void Show(ClothesPart part)
    {
        Open(part);
    }

    public void ShowCostumes()
    {
        Open(null);
    }

    private void Open(ClothesPart? part)
    {
        if (part != Part)
        {
            Part = part;
            ShowNewRow();
        }
    }

    private void AddNewClothes()
    {
        if (NewRow() != Pager.Row)
        {
            ShowNewRow();
        }
    }

    private void ShowNewRow()
    {
        Pager.Show(NewRow());
        RowChanged?.Invoke();
    }

    private ClothesRow NewRow()
    {
        return Part is { } part ? ClothesRow.For(part, Pieces.Count) : ClothesRow.ForCostumes(Costumes.Count);
    }
}
