using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.ViewModels.Clothes;
using App.ViewModels.Shop;
using App.ViewModels.Stats;
using App.ViewModels.Tricks;

using Core.BoneCollect;
using Core.BoneFetch;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Rulebook;
using Core.Settings;

namespace App.ViewModels;

public partial class MenuViewModel : ObservableObject
{
    private readonly PetMenu _menu;
    private readonly MenuNavigation _navigation;
    private readonly DayNightClock _clock;
    private readonly BoneSpot _boneSpot;
    private readonly BoneCollecting _boneCollecting;
    private readonly BookShow _book;
    private ThemeVariant _theme;
    private ITransform _popTransform = new ScaleTransform();
    private double _popOpacity = 1;
    private MenuSpot? _spot;

    public MenuViewModel(PetMenu menu, MenuNavigation navigation, DayNightClock clock, BoneSpot boneSpot, BoneCollecting boneCollecting, BookShow book, SceneViewModel scene, CareViewModel care, TricksViewModel tricks, OptionsViewModel options, StatsViewModel stats, ShopFrontViewModel shopFront, ShopViewModel shop, ToysViewModel toys, ClothesViewModel clothes, RondaSettings settings)
    {
        _boneSpot = boneSpot;
        _boneCollecting = boneCollecting;
        _book = book;
        Care = care;
        Tricks = tricks;
        Options = options;
        Stats = stats;
        ShopFront = shopFront;
        Shop = shop;
        Toys = toys;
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
    }

    public SceneViewModel Scene { get; }

    public CareViewModel Care { get; }

    public TricksViewModel Tricks { get; }

    public OptionsViewModel Options { get; }

    public StatsViewModel Stats { get; }

    public ShopFrontViewModel ShopFront { get; }

    public ShopViewModel Shop { get; }

    public ToysViewModel Toys { get; }

    public ClothesViewModel Clothes { get; }

    public ThemeVariant Theme
    {
        get => _theme;
        private set => SetProperty(ref _theme, value);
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

    public bool ShowsCare => _navigation.Tab == MenuTab.Care;

    public bool ShowsTricks => _navigation.Tab == MenuTab.Tricks;

    public bool ShowsShop => _navigation.Tab == MenuTab.Shop;

    public bool ShowsShopFront => _navigation.ShowsShopFront;

    public bool ShowsShopClothing => _navigation.ShowsShopClothing;

    public bool ShowsShopToys => _navigation.ShowsShopToys;

    public bool ShowsClothes => _navigation.Tab == MenuTab.Clothes;

    public bool ShowsStats => _navigation.Tab == MenuTab.Stats;

    public bool ShowsOptions => _navigation.Tab == MenuTab.Options;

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

    [RelayCommand]
    private void Close()
    {
        _menu.Close();
    }

    [RelayCommand]
    private void OpenRulebook()
    {
        _menu.Close();
        _book.Open();
    }

    [RelayCommand]
    private void ShowTab(MenuTab tab)
    {
        _navigation.Show(tab);
    }

    private void ShowPage()
    {
        OnPropertyChanged(nameof(ShowsCare));
        OnPropertyChanged(nameof(ShowsTricks));
        OnPropertyChanged(nameof(ShowsShop));
        OnPropertyChanged(nameof(ShowsShopFront));
        OnPropertyChanged(nameof(ShowsShopClothing));
        OnPropertyChanged(nameof(ShowsShopToys));
        OnPropertyChanged(nameof(ShowsClothes));
        OnPropertyChanged(nameof(ShowsStats));
        OnPropertyChanged(nameof(ShowsOptions));
    }

    private void CheckDayOrNight()
    {
        DayOrNight look = _clock.Now();
        Theme = look.ToThemeVariant();
        Scene.Show(look);
    }
}
