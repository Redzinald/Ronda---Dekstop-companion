using Avalonia.Animation;
using Avalonia.Controls;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Core.Clothes;

namespace App.ViewModels.Clothes;

public partial class RowViewModel : ObservableObject
{
    private readonly RowPager _pager;
    private Transitions? _slide;

    public RowViewModel(RowPager pager)
    {
        _pager = pager;
        pager.Replaced += () => Refresh(slide: null);
        pager.Shifted += () => Refresh([new DoubleTransition { Property = Canvas.LeftProperty, Duration = pager.SlideTime }]);
    }

    public Transitions? Slide
    {
        get => _slide;
        private set => SetProperty(ref _slide, value);
    }

    public double Left => -_pager.Shift;

    public double ViewWidth => _pager.Row.ViewWidth;

    public bool IsPaged => _pager.Row.IsPaged;

    private bool CanShowEarlier => _pager.CanShowEarlier;

    private bool CanShowMore => _pager.CanShowMore;

    [RelayCommand(CanExecute = nameof(CanShowEarlier))]
    private void ShowEarlier()
    {
        _pager.ShowEarlier();
    }

    [RelayCommand(CanExecute = nameof(CanShowMore))]
    private void ShowMore()
    {
        _pager.ShowMore();
    }

    private void Refresh(Transitions? slide)
    {
        Slide = slide;
        OnPropertyChanged(nameof(Left));
        OnPropertyChanged(nameof(ViewWidth));
        OnPropertyChanged(nameof(IsPaged));
        ShowEarlierCommand.NotifyCanExecuteChanged();
        ShowMoreCommand.NotifyCanExecuteChanged();
    }
}
