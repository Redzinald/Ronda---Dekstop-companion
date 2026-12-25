using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;

using Core.Feeding;
using Core.Menu;
using Core.Petting;
using Core.Play;
using Core.Rest;
using Core.Snacks;
using Core.Stats;

namespace App.ViewModels;

public partial class CareViewModel : ObservableObject
{
    private const string FeedLabel = "Feed";

    private readonly PetMenu _menu;
    private readonly MenuTiles _tiles;
    private readonly Feeding _feeding;
    private readonly Snacking _snacking;
    private readonly Playing _playing;
    private readonly ToyBox _toys;
    private readonly ToyPictures _toyPictures;
    private readonly Stroking _stroking;
    private readonly Resting _resting;
    private bool _canFeed = true;
    private bool _canSnack = true;
    private bool _canPlay = true;
    private bool _isUp = true;
    private string? _snacksTip;
    private string? _playTip;
    private string _feedText = FeedLabel;

    public CareViewModel(PetMenu menu, MenuTiles tiles, Feeding feeding, Snacking snacking, SnackStock stock, Playing playing, ToyBox toys, ToyPictures toyPictures, Stroking stroking, Resting resting, Meters meters, MenuIcons icons)
    {
        _menu = menu;
        _tiles = tiles;
        _feeding = feeding;
        _snacking = snacking;
        _playing = playing;
        _toys = toys;
        _toyPictures = toyPictures;
        _stroking = stroking;
        _resting = resting;
        Icons = icons;

        meters.Changed += CheckTiles;
        stock.Changed += CheckTiles;
        toys.Changed += CheckTiles;
        toys.Changed += ShowToy;
        menu.Opened += CheckTiles;
        CheckTiles();
    }

    public MenuIcons Icons { get; }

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
                OnPropertyChanged(nameof(PlayPicture));
                PlayCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public IImage PlayPicture => _toyPictures.ToPlayWith(_toys.Picked, CanPlay);

    public string PlayText => _toys.Picked.ToPlayText();

    public bool CanSwapToy => _toys.CanSwap;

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
    private void Play()
    {
        _playing.Request();
        _menu.Close();
    }

    [RelayCommand]
    private void SwapToy()
    {
        _toys.Next();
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

    private void ShowToy()
    {
        OnPropertyChanged(nameof(PlayPicture));
        OnPropertyChanged(nameof(PlayText));
        OnPropertyChanged(nameof(CanSwapToy));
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
            { HasNoToy: true } => "Buy a toy in the Shop first",
            { IsTooHungryToPlay: true } => "Too hungry to play",
            _ => "Too tired to play",
        };
        CanFeed = _tiles.CanFeed;
        FeedText = nextMealIn == TimeSpan.Zero ? FeedLabel : $"{FeedLabel} in {nextMealIn.ToWaitText()}";
    }
}
