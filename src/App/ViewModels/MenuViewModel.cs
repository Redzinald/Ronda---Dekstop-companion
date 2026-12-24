using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;
using App.ViewModels.Clothes;
using App.ViewModels.Shop;
using App.ViewModels.Stats;

using Core.BoneCollect;
using Core.BoneFetch;
using Core.Feeding;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Petting;
using Core.Play;
using Core.Rest;
using Core.Settings;

namespace App.ViewModels;

public partial class MenuViewModel : ObservableObject
{
    private const string FeedLabel = "Feed";

    private readonly PetMenu _menu;
    private readonly MenuNavigation _navigation;
    private readonly DayNightClock _clock;
    private readonly Feeding _feeding;
    private readonly Hunger _hunger;
    private readonly BallPlay _ballPlay;
    private readonly Stroking _stroking;
    private readonly Resting _resting;
    private readonly BoneSpot _boneSpot;
    private readonly BoneCollecting _boneCollecting;
    private ThemeVariant _theme;
    private ITransform _popTransform = new ScaleTransform();
    private double _popOpacity = 1;
    private MenuSpot? _spot;
    private bool _canFeed = true;
    private string _feedText = FeedLabel;

    public MenuViewModel(PetMenu menu, MenuNavigation navigation, DayNightClock clock, Feeding feeding, Hunger hunger, BallPlay ballPlay, Stroking stroking, Resting resting, BoneSpot boneSpot, BoneCollecting boneCollecting, MenuIcons icons, SceneViewModel scene, OptionsViewModel options, StatsViewModel stats, ShopViewModel shop, ClothesViewModel clothes, RondaSettings settings)
    {
        _feeding = feeding;
        _hunger = hunger;
        _ballPlay = ballPlay;
        _stroking = stroking;
        _resting = resting;
        _boneSpot = boneSpot;
        _boneCollecting = boneCollecting;
        Icons = icons;
        Options = options;
        Stats = stats;
        Shop = shop;
        Clothes = clothes;
        _menu = menu;
        _navigation = navigation;
        _navigation.Changed += ShowPage;
        _clock = clock;
        Scene = scene;
        DayOrNight look = clock.Now();
        _theme = look.ToThemeVariant();
        scene.Show(look);
        clock.ForcedChanged += CheckDayOrNight;

        DispatcherTimer timer = new() { Interval = settings.DayNightCheckInterval };
        timer.Tick += (_, _) => CheckDayOrNight();
        timer.Start();

        DispatcherTimer hungerTimer = new() { Interval = settings.HungerCheckInterval };
        hungerTimer.Tick += (_, _) => CheckHunger();
        menu.Opened += () =>
        {
            CheckHunger();
            hungerTimer.Start();
        };
        menu.Closed += hungerTimer.Stop;
        CheckHunger();
    }

    public SceneViewModel Scene { get; }

    public MenuIcons Icons { get; }

    public OptionsViewModel Options { get; }

    public StatsViewModel Stats { get; }

    public ShopViewModel Shop { get; }

    public ClothesViewModel Clothes { get; }

    public ThemeVariant Theme
    {
        get => _theme;
        private set => SetProperty(ref _theme, value);
    }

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

    public string FeedText
    {
        get => _feedText;
        private set => SetProperty(ref _feedText, value);
    }

    public ITransform PopTransform
    {
        get => _popTransform;
        private set => SetProperty(ref _popTransform, value);
    }

    public double PopOpacity
    {
        get => _popOpacity;
        private set => SetProperty(ref _popOpacity, value);
    }

    public RelativePoint PopOrigin => new(_spot?.TailTipX ?? MenuLayout.TailTipX, _spot?.TailTipY ?? MenuLayout.TailTipY, RelativeUnit.Absolute);

    public double TailShift => (_spot?.TailTipY ?? MenuLayout.TailTipY) - MenuLayout.TailTipY;

    public bool IsRightOfPet => _spot?.Side == MenuSide.RightOfPet;

    public bool ShowsInteractives => _navigation.Tab == MenuTab.Interactives;

    public bool ShowsStats => _navigation.Tab == MenuTab.Stats;

    public bool ShowsShop => _navigation.Tab == MenuTab.Shop;

    public bool ShowsClothes => _navigation.Tab == MenuTab.Clothes;

    public bool ShowsOptions => _navigation.Tab == MenuTab.Options;

    public bool ShowsSound => _navigation.OptionsPage == OptionsPage.Sound;

    public bool ShowsBehaviour => _navigation.OptionsPage == OptionsPage.Behaviour;

    public bool ShowsSkin => _navigation.OptionsPage == OptionsPage.Skin;

    public Coordinates Place(Coordinates petPosition, DogWindowDimensions pet, SpaceWithoutTaskbar workArea, double scaling)
    {
        MenuSpot spot = MenuPlacement.Place(petPosition, pet, workArea, scaling);
        if (spot != _spot)
        {
            _spot = spot;
            OnPropertyChanged(nameof(PopOrigin));
            OnPropertyChanged(nameof(TailShift));
            OnPropertyChanged(nameof(IsRightOfPet));
        }

        return spot.WindowPosition;
    }

    public bool CatchesMouse(Coordinates cursor)
    {
        return _menu.IsOpen && _spot is not null && _spot.CatchesMouse(cursor);
    }

    public void ShowPop(TimeSpan sinceLastFrame)
    {
        PopLook look = _menu.Advance(sinceLastFrame);
        PopTransform = new ScaleTransform(look.Scale, look.Scale);
        PopOpacity = look.Opacity;
    }

    public void CollectDebugBone(Coordinates pet, DogWindowDimensions petSize, SpaceWithoutTaskbar workArea)
    {
        if (_boneSpot.MouthAt(pet, petSize) is { } bone)
        {
            _boneCollecting.Collect(bone, workArea, petSize.Scale);
        }
    }

    [RelayCommand]
    private void SwitchDayAndNight()
    {
        _clock.SwitchLook();
    }

    [RelayCommand(CanExecute = nameof(CanFeed))]
    private void Feed()
    {
        _feeding.Serve();
        _menu.Close();
    }

    [RelayCommand]
    private void PlayBall()
    {
        _ballPlay.Request();
        _menu.Close();
    }

    [RelayCommand]
    private void Pet()
    {
        _stroking.Request();
        _menu.Close();
    }

    [RelayCommand]
    private void Rest()
    {
        _resting.Request();
        _menu.Close();
    }

    [RelayCommand]
    private void Close()
    {
        _menu.Close();
    }

    [RelayCommand]
    private void ShowTab(MenuTab tab)
    {
        _navigation.Show(tab);
    }

    [RelayCommand]
    private void ShowOptionsPage(OptionsPage page)
    {
        _navigation.Show(page);
    }

    private void ShowPage()
    {
        OnPropertyChanged(nameof(ShowsInteractives));
        OnPropertyChanged(nameof(ShowsStats));
        OnPropertyChanged(nameof(ShowsShop));
        OnPropertyChanged(nameof(ShowsClothes));
        OnPropertyChanged(nameof(ShowsOptions));
        OnPropertyChanged(nameof(ShowsSound));
        OnPropertyChanged(nameof(ShowsBehaviour));
        OnPropertyChanged(nameof(ShowsSkin));
    }

    private void CheckHunger()
    {
        TimeSpan fullFor = _hunger.FullFor;
        CanFeed = fullFor == TimeSpan.Zero;
        FeedText = CanFeed ? FeedLabel : $"{FeedLabel} in {fullFor.ToWaitText()}";
    }

    private void CheckDayOrNight()
    {
        DayOrNight look = _clock.Now();
        Theme = look.ToThemeVariant();
        Scene.Show(look);
    }
}
