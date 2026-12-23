using CommunityToolkit.Mvvm.ComponentModel;

using Core.Clothes;

namespace App.ViewModels.Clothes;

public abstract class PlaceViewModel(ClothesBrowser browser, int index) : ObservableObject
{
    public double Left { get; } = browser.Row.LeftOf(index);

    public double Width { get; } = browser.Row.PlaceWidth;

    public bool IsInView => browser.Row.IsInView(index, browser.Shift);

    public virtual void Refresh()
    {
        OnPropertyChanged(string.Empty);
    }
}
