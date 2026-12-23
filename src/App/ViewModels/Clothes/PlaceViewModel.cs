using CommunityToolkit.Mvvm.ComponentModel;

using Core.Clothes;

namespace App.ViewModels.Clothes;

public abstract class PlaceViewModel(RowPager pager, int index) : ObservableObject
{
    public double Left { get; } = pager.Row.LeftOf(index);

    public double Width { get; } = pager.Row.PlaceWidth;

    public bool IsInView => pager.IsInView(index);

    public virtual void Refresh()
    {
        OnPropertyChanged(string.Empty);
    }
}
