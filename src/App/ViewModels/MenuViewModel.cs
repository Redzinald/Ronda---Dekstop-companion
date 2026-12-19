using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;

using Core.Feeding;
using Core.Ground;
using Core.Menu;
using Core.Pet;
using Core.Settings;

namespace App.ViewModels;

public partial class MenuViewModel : ObservableObject
{
    private readonly PetMenu _menu;
    private readonly MenuNavigation _navigation;
    private readonly DayNightClock _clock;
    private readonly Feeding _feeding;
    private ThemeVariant _theme;
    private ITransform _popTransform = new ScaleTransform();
    private double _popOpacity = 1;
    private MenuSpot? _spot;

    public MenuViewModel(PetMenu menu, MenuNavigation navigation, DayNightClock clock, Feeding feeding, SceneViewModel scene, OptionsViewModel options, RondaSettings settings)
    {
        _feeding = feeding;
        Options = options;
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

    public OptionsViewModel Options { get; }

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

    public bool ShowsInteractives => _navigation.Tab == MenuTab.Interactives;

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

    [RelayCommand]
    private void SwitchDayAndNight()
    {
        _clock.SwitchLook();
    }

    [RelayCommand]
    private void Feed()
    {
        _feeding.Serve();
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
        OnPropertyChanged(nameof(ShowsOptions));
        OnPropertyChanged(nameof(ShowsSound));
        OnPropertyChanged(nameof(ShowsBehaviour));
        OnPropertyChanged(nameof(ShowsSkin));
    }

    private void CheckDayOrNight()
    {
        DayOrNight look = _clock.Now();
        Theme = look.ToThemeVariant();
        Scene.Show(look);
    }
}
