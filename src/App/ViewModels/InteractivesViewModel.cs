using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;
using App.ViewModels.Tricks;

using Core.Feeding;
using Core.Menu;
using Core.Petting;
using Core.Play;
using Core.Rest;
using Core.Snacks;
using Core.Stats;

namespace App.ViewModels;

public partial class InteractivesViewModel : ObservableObject
{
    private const string FeedLabel = "Feed";

    private readonly PetMenu _menu;
    private readonly MenuNavigation _navigation;
    private readonly MenuTiles _tiles;
    private readonly Feeding _feeding;
    private readonly Snacking _snacking;
    private readonly BallPlay _ballPlay;
    private readonly Stroking _stroking;
    private readonly Resting _resting;
    private bool _canFeed = true;
    private bool _canSnack = true;
    private bool _canPlay = true;
    private bool _isUp = true;
    private string? _snacksTip;
    private string? _playTip;
    private string _feedText = FeedLabel;

    public InteractivesViewModel(PetMenu menu, MenuNavigation navigation, MenuTiles tiles, Feeding feeding, Snacking snacking, SnackStock stock, BallPlay ballPlay, Stroking stroking, Resting resting, Meters meters, MenuIcons icons, TricksViewModel tricks)
    {
        _menu = menu;
        _navigation = navigation;
        _tiles = tiles;
        _feeding = feeding;
        _snacking = snacking;
        _ballPlay = ballPlay;
        _stroking = stroking;
        _resting = resting;
        Icons = icons;
        Tricks = tricks;

        navigation.Changed += ShowPageThatIsOpen;
        meters.Changed += CheckTiles;
        stock.Changed += CheckTiles;
        menu.Opened += CheckTiles;
        CheckTiles();
    }

    public MenuIcons Icons { get; }

    public TricksViewModel Tricks { get; }

    public bool ShowsCare => _navigation.InteractivesPage == InteractivesPage.Care;

    public bool ShowsTricks => _navigation.InteractivesPage == InteractivesPage.Tricks;

    public bool CanFeed
    {
        get => _canFeed;
        private set
        {
            if (SetProperty(ref _canFeed, value))
            {
                FeedCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public bool CanSnack
    {
        get => _canSnack;
        private set
        {
            if (SetProperty(ref _canSnack, value))
            {
                SnacksCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string? SnacksTip
    {
        get => _snacksTip;
        private set => SetProperty(ref _snacksTip, value);
    }

    public bool CanPlay
    {
        get => _canPlay;
        private set
        {
            if (SetProperty(ref _canPlay, value))
            {
                PlayBallCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string? PlayTip
    {
        get => _playTip;
        private set => SetProperty(ref _playTip, value);
    }

    public bool IsUp
    {
        get => _isUp;
        private set
        {
            if (SetProperty(ref _isUp, value))
            {
                PetCommand.NotifyCanExecuteChanged();
                RestCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string FeedText
    {
        get => _feedText;
        private set => SetProperty(ref _feedText, value);
    }

    [RelayCommand]
    private void ShowPage(InteractivesPage page)
    {
        _navigation.Show(page);
    }

    [RelayCommand(CanExecute = nameof(CanFeed))]
    private void Feed()
    {
        _feeding.Serve();
        _menu.Close();
    }

    [RelayCommand(CanExecute = nameof(CanSnack))]
    private void Snacks()
    {
        _snacking.Request();
        _menu.Close();
    }

    [RelayCommand(CanExecute = nameof(CanPlay))]
    private void PlayBall()
    {
        _ballPlay.Request();
        _menu.Close();
    }

    [RelayCommand(CanExecute = nameof(IsUp))]
    private void Pet()
    {
        _stroking.Request();
        _menu.Close();
    }

    [RelayCommand(CanExecute = nameof(IsUp))]
    private void Rest()
    {
        _resting.Request();
        _menu.Close();
    }

    private void ShowPageThatIsOpen()
    {
        OnPropertyChanged(nameof(ShowsCare));
        OnPropertyChanged(nameof(ShowsTricks));
    }

    private void CheckTiles()
    {
        TimeSpan nextMealIn = _tiles.NextMealIn;
        IsUp = _tiles.IsUp;
        CanSnack = _tiles.CanSnack;
        SnacksTip = _tiles.IsOutOfSnacks ? "No snacks left" : null;
        CanPlay = _tiles.CanPlay;
        PlayTip = _tiles switch
        {
            { CanPlay: true } => null,
            { IsTooHungryToPlay: true } => "Too hungry to play",
            _ => "Too tired to play",
        };
        CanFeed = _tiles.CanFeed;
        FeedText = nextMealIn == TimeSpan.Zero ? FeedLabel : $"{FeedLabel} in {nextMealIn.ToWaitText()}";
    }
}
