using Core.Interfaces;
using Core.Settings;

namespace Core.Clothes;

public class ClothesBrowser
{
    private readonly Wardrobe _wardrobe;
    private readonly ISystemAnimations _animations;
    private readonly RondaSettings _settings;

    public ClothesBrowser(Wardrobe wardrobe, ISystemAnimations animations, RondaSettings settings)
    {
        _wardrobe = wardrobe;
        _animations = animations;
        _settings = settings;
        Row = NewRow();
    }

    public event Action? RowChanged;

    public event Action? Shifted;

    public ClothesPart? Part { get; private set; } = ClothesPart.Head;

    public bool ShowsCostumes => Part is null;

    public ClothesRow Row { get; private set; }

    public int Shift { get; private set; }

    public bool CanShowEarlier => Shift > 0;

    public bool CanShowMore => Shift < Row.MaxShift;

    public TimeSpan SlideTime => _animations.AreOn ? _settings.ClothesSlide : TimeSpan.Zero;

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

    public void ShowEarlier()
    {
        MoveTo(Shift - ClothesRow.PageStep);
    }

    public void ShowMore()
    {
        MoveTo(Shift + ClothesRow.PageStep);
    }

    private void Open(ClothesPart? part)
    {
        if (part != Part)
        {
            Part = part;
            Row = NewRow();
            Shift = 0;
            RowChanged?.Invoke();
        }
    }

    private void MoveTo(int shift)
    {
        int allowed = Math.Clamp(shift, 0, Row.MaxShift);
        if (allowed != Shift)
        {
            Shift = allowed;
            Shifted?.Invoke();
        }
    }

    private ClothesRow NewRow()
    {
        return Part is { } part ? ClothesRow.For(part, Pieces.Count) : ClothesRow.ForCostumes(Costumes.Count);
    }
}
