using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Controls;
using App.Extensions;
using App.Services;

using Core.Animation;
using Core.Clothes;
using Core.Menu;
using Core.Menu.Scene;
using Core.Pet;
using Core.Settings;

namespace App.ViewModels.Clothes;

public partial class ClothesViewModel : ObservableObject
{
    private readonly Wardrobe _wardrobe;
    private readonly ClothesBrowser _browser;
    private readonly ClothesPictures _pictures;
    private readonly MenuNavigation _navigation;
    private readonly SceneClock _clock;
    private readonly ClipCatalog _clips;
    private readonly DogDresser _dresser;
    private readonly DispatcherTimer _timer;
    private DogLook _dog;
    private int _dogFrame;
    private IReadOnlyList<PlaceViewModel> _places = [];
    private Transitions? _slide;

    public ClothesViewModel(Wardrobe wardrobe, ClothesBrowser browser, ClothesPictures pictures, MenuNavigation navigation, SceneClock clock, ClipCatalog clips, DogDresser dresser, RondaSettings settings)
    {
        _wardrobe = wardrobe;
        _browser = browser;
        _pictures = pictures;
        _navigation = navigation;
        _clock = clock;
        _clips = clips;
        _dresser = dresser;
        _dog = LookNow();
        Head = new PartTagViewModel(ClothesPart.Head, wardrobe, browser);
        Face = new PartTagViewModel(ClothesPart.Face, wardrobe, browser);
        Neck = new PartTagViewModel(ClothesPart.Neck, wardrobe, browser);
        Body = new PartTagViewModel(ClothesPart.Body, wardrobe, browser);
        Paws = new PartTagViewModel(ClothesPart.Paws, wardrobe, browser);

        _timer = new DispatcherTimer { Interval = settings.Scene.RedrawInterval };
        _timer.Tick += (_, _) => ShowNextFrame();
        clock.Changed += AnimateWhileShown;
        navigation.Changed += AnimateWhileShown;

        wardrobe.Changed += Refresh;
        wardrobe.Changed += ShowDog;
        browser.RowChanged += ShowRow;
        browser.Shifted += Slide;
        ShowRow();
    }

    public PartTagViewModel Head { get; }

    public PartTagViewModel Face { get; }

    public PartTagViewModel Neck { get; }

    public PartTagViewModel Body { get; }

    public PartTagViewModel Paws { get; }

    public DogLook Dog
    {
        get => _dog;
        private set => SetProperty(ref _dog, value);
    }

    public IReadOnlyList<PlaceViewModel> Places
    {
        get => _places;
        private set => SetProperty(ref _places, value);
    }

    public Transitions? SlideTransition
    {
        get => _slide;
        private set => SetProperty(ref _slide, value);
    }

    public double RowLeft => -_browser.Shift;

    public double RowViewWidth => _browser.Row.ViewWidth;

    public bool IsPaged => _browser.Row.IsPaged;

    public bool ShowsCostumes => _browser.ShowsCostumes;

    public bool IsEmpty => Places.Count == 0;

    public string EmptyText => _browser.Part is { } part ? $"Nothing for his {part.ToText().ToLowerInvariant()} yet" : "No full costumes yet";

    private bool CanShowEarlier => _browser.CanShowEarlier;

    private bool CanShowMore => _browser.CanShowMore;

    private bool CanTakeAllOff => !_wardrobe.WearsNothing;

    [RelayCommand]
    private void ShowPart(ClothesPart part)
    {
        _browser.Show(part);
    }

    [RelayCommand]
    private void ShowCostumes()
    {
        _browser.ShowCostumes();
    }

    [RelayCommand(CanExecute = nameof(CanShowEarlier))]
    private void ShowEarlier()
    {
        _browser.ShowEarlier();
    }

    [RelayCommand(CanExecute = nameof(CanShowMore))]
    private void ShowMore()
    {
        _browser.ShowMore();
    }

    [RelayCommand(CanExecute = nameof(CanTakeAllOff))]
    private void TakeAllOff()
    {
        _wardrobe.TakeAllOff();
    }

    private void ShowRow()
    {
        SlideTransition = null;
        Places =
        [
            .. _browser.Pieces.Select((info, index) => new PieceViewModel(info, _wardrobe, _pictures, _browser, index)),
            .. _browser.Costumes.Select((costume, index) => new CostumeViewModel(costume, _wardrobe, _pictures, _browser, index)),
        ];
        Refresh();
    }

    private void Slide()
    {
        SlideTransition = [new DoubleTransition { Property = Canvas.LeftProperty, Duration = _browser.SlideTime }];
        Refresh();
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(RowLeft));
        OnPropertyChanged(nameof(RowViewWidth));
        OnPropertyChanged(nameof(IsPaged));
        OnPropertyChanged(nameof(ShowsCostumes));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(EmptyText));
        ShowEarlierCommand.NotifyCanExecuteChanged();
        ShowMoreCommand.NotifyCanExecuteChanged();
        TakeAllOffCommand.NotifyCanExecuteChanged();
        foreach (PartTagViewModel tag in (PartTagViewModel[])[Head, Face, Neck, Body, Paws])
        {
            tag.Refresh();
        }

        foreach (PlaceViewModel place in Places)
        {
            place.Refresh();
        }
    }

    private void AnimateWhileShown()
    {
        _timer.IsEnabled = _clock.IsMoving && _navigation.Tab == MenuTab.Clothes;
        ShowDog();
    }

    private void ShowNextFrame()
    {
        if (_clips.FrameAt(ClipNames.IdleLoop, _clock.Seconds) != _dogFrame)
        {
            ShowDog();
        }
    }

    private void ShowDog()
    {
        Dog = LookNow();
    }

    private DogLook LookNow()
    {
        _dogFrame = _clips.FrameAt(ClipNames.IdleLoop, _clock.Seconds);
        return _dresser.LookOf(ClipNames.IdleLoop, _dogFrame, Facing.Left, _wardrobe.Worn);
    }
}
