using Core.Interfaces;
using Core.Settings;

namespace Core.Clothes;

public class RowPager(ISystemAnimations animations, RondaSettings settings)
{
    public event Action? Replaced;

    public event Action? Shifted;

    public ClothesRow Row { get; private set; } = ClothesRow.ForCostumes(0);

    public int Shift { get; private set; }

    public bool CanShowEarlier => Shift > 0;

    public bool CanShowMore => Shift < Row.MaxShift;

    public TimeSpan SlideTime => animations.AreOn ? settings.ClothesSlide : TimeSpan.Zero;

    public void Show(ClothesRow row, int withInView = 0)
    {
        Row = row;
        Shift = row.IsInView(withInView, 0) ? 0 : Math.Min(row.LeftOf(withInView), row.MaxShift);
        Replaced?.Invoke();
    }

    public void KeepPlaceIn(ClothesRow row)
    {
        Row = row;
        Shift = Math.Min(Shift, row.MaxShift);
        Replaced?.Invoke();
    }

    public bool IsInView(int index)
    {
        return Row.IsInView(index, Shift);
    }

    public void ShowEarlier()
    {
        MoveTo(Shift - Row.PageStep);
    }

    public void ShowMore()
    {
        MoveTo(Shift + Row.PageStep);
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
}
