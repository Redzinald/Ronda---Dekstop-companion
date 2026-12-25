using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Services;

using Core.Menu;
using Core.Stats;
using Core.Tricks;

namespace App.ViewModels.Tricks;

public partial class TricksViewModel : ObservableObject
{
    private readonly TrickPager _pager;
    private readonly Dictionary<Trick, TrickViewModel> _tricks;

    public TricksViewModel(TrickBoard board, TrickPager pager, TrickPhotos photos, Meters meters, PetMenu menu)
    {
        _pager = pager;
        _tricks = Enum.GetValues<Trick>().ToDictionary(trick => trick, trick => new TrickViewModel(trick, board, photos.Of(trick)));

        pager.Changed += ShowPlanks;
        board.Changed += Refresh;
        meters.Changed += Refresh;
        menu.Opened += Refresh;
    }

    public IReadOnlyList<TrickViewModel> Shown => [.. _pager.Shown.Select(trick => _tricks[trick])];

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

    private void ShowPlanks()
    {
        OnPropertyChanged(nameof(Shown));
        ShowEarlierCommand.NotifyCanExecuteChanged();
        ShowMoreCommand.NotifyCanExecuteChanged();
    }

    private void Refresh()
    {
        foreach (TrickViewModel trick in _tricks.Values)
        {
            trick.Refresh();
        }
    }
}
