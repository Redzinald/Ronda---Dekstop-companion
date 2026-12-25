using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Services;

using Core.Clothes;
using Core.Menu;
using Core.Pet;
using Core.Shop;

namespace App.ViewModels.Clothes;

public partial class ClothesViewModel : ObservableObject
{
    private readonly Wardrobe _wardrobe;
    private readonly ClothesBrowser _browser;
    private readonly ClothesPictures _pictures;
    private readonly ShopStall _stall;
    private readonly MenuNavigation _navigation;
    private IReadOnlyList<PlaceViewModel> _places = [];

    public ClothesViewModel(Wardrobe wardrobe, CoatChoice coat, ClothesBrowser browser, ClothesPictures pictures, ShopStall stall, MenuNavigation navigation, MenuDogFactory dogs)
    {
        _wardrobe = wardrobe;
        _browser = browser;
        _pictures = pictures;
        _stall = stall;
        _navigation = navigation;
        Dog = dogs.DogOn(MenuTab.Clothes, Facing.Left, () => wardrobe.Worn);
        Row = new RowViewModel(browser.Pager);
        Head = new PartTagViewModel(ClothesPart.Head, wardrobe, browser);
        Face = new PartTagViewModel(ClothesPart.Face, wardrobe, browser);
        Neck = new PartTagViewModel(ClothesPart.Neck, wardrobe, browser);
        Body = new PartTagViewModel(ClothesPart.Body, wardrobe, browser);
        Paws = new PartTagViewModel(ClothesPart.Paws, wardrobe, browser);
        ShowsCoats = coat.CanChoose;
        Coats = [.. Enum.GetValues<Coat>().Select(each => new CoatDotViewModel(each, coat))];

        wardrobe.Changed += Refresh;
        wardrobe.Changed += Dog.Refresh;
        coat.Changed += RefreshCoats;
        browser.RowChanged += ShowRow;
        browser.Pager.Shifted += Refresh;
        ShowRow();
    }

    public MenuDogViewModel Dog { get; }

    public RowViewModel Row { get; }

    public PartTagViewModel Head { get; }

    public PartTagViewModel Face { get; }

    public PartTagViewModel Neck { get; }

    public PartTagViewModel Body { get; }

    public PartTagViewModel Paws { get; }

    public bool ShowsCoats { get; }

    public IReadOnlyList<CoatDotViewModel> Coats { get; }

    public IReadOnlyList<PlaceViewModel> Places
    {
        get => _places;
        private set => SetProperty(ref _places, value);
    }

    public bool ShowsCostumes => _browser.ShowsCostumes;

    public bool IsEmpty => Places.Count == 0;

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

    [RelayCommand]
    private void LookInTheShop()
    {
        if (_browser.Part is { } part)
        {
            _stall.Show(part);
        }
        else
        {
            _stall.ShowCostumes();
        }

        _navigation.Show(ShopPage.Clothing);
    }

    [RelayCommand(CanExecute = nameof(CanTakeAllOff))]
    private void TakeAllOff()
    {
        _wardrobe.TakeAllOff();
    }

    private void ShowRow()
    {
        Places =
        [
            .. _browser.Pieces.Select((info, index) => new PieceViewModel(info, _wardrobe, _pictures, _browser.Pager, index)),
            .. _browser.Costumes.Select((costume, index) => new CostumeViewModel(costume, _wardrobe, _pictures, _browser.Pager, index)),
        ];
        Refresh();
    }

    private void RefreshCoats()
    {
        foreach (CoatDotViewModel coat in Coats)
        {
            coat.Refresh();
        }
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(ShowsCostumes));
        OnPropertyChanged(nameof(IsEmpty));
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
}
