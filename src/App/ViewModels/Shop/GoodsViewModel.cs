using Avalonia.Media;

using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.ViewModels.Clothes;

using Core.Clothes;

namespace App.ViewModels.Shop;

public abstract partial class GoodsViewModel(RowPager pager, int index) : PlaceViewModel(pager, index)
{
    public abstract IImage Picture { get; }

    public abstract int Price { get; }

    public abstract bool IsYours { get; }

    public abstract bool IsPicked { get; }

    public string ScreenReaderName => $"{Name}, {(IsYours ? "yours" : Price.ToBonesText())}{(IsPicked ? ", picked" : string.Empty)}";

    protected abstract string Name { get; }

    [RelayCommand]
    protected abstract void Pick();
}
