using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;
using App.ViewModels.Clothes;

using Core.Clothes;
using Core.Menu;
using Core.Pet;
using Core.Settings;
using Core.Shop;

namespace App.ViewModels.Shop;

public partial class ShopViewModel : ObservableObject
{
    private readonly ShopStall _stall;
    private readonly Bones _bones;
    private readonly Wardrobe _wardrobe;
    private readonly ClothesPictures _pictures;
    private readonly RondaSettings _settings;
    private IReadOnlyList<GoodsViewModel> _goods = [];
    private IReadOnlyList<ColourDotViewModel> _dots = [];

    public ShopViewModel(ShopStall stall, Bones bones, Wardrobe wardrobe, ClothesPictures pictures, MenuDogFactory dogs, RondaSettings settings)
    {
        _stall = stall;
        _bones = bones;
        _wardrobe = wardrobe;
        _pictures = pictures;
        _settings = settings;
        Dog = dogs.DogOn(MenuTab.Shop, Facing.Right, () => stall.TriesOn);
        Row = new RowViewModel(stall.Pager);
        Shelves =
        [
            .. ShopShelves.All.Select(shelf => new ShelfTabViewModel(shelf, stall)),
            new ShelfTabViewModel(null, stall),
        ];

        stall.ShelfChanged += ShowShelf;
        stall.PickedChanged += ShowPicked;
        stall.Pager.Shifted += Refresh;
        bones.Changed += Refresh;
        wardrobe.Changed += Refresh;
        wardrobe.Changed += Dog.Refresh;
        ShowShelf();
    }

    public MenuDogViewModel Dog { get; }

    public RowViewModel Row { get; }

    public IReadOnlyList<ShelfTabViewModel> Shelves { get; }

    public IReadOnlyList<GoodsViewModel> Goods
    {
        get => _goods;
        private set => SetProperty(ref _goods, value);
    }

    public IReadOnlyList<ColourDotViewModel> Dots
    {
        get => _dots;
        private set => SetProperty(ref _dots, value);
    }

    public int BonesCount => _bones.Count;

    public string BonesText => $"You have {_bones.Count.ToBonesText()}";

    public string? PickedName => _stall.PickedCostume?.Name.ToText() ?? _stall.Picked?.Piece.ToFullText();

    public string? PiecesText => _stall.PickedCostume is { } costume ? costume.ToOwnedText(_wardrobe.CountOwned(costume)) : null;

    public bool CanBuy => _stall.Offer == Offer.Buy;

    public bool IsYours => _stall.Offer == Offer.Yours;

    public string ButtonText => _stall.Offer switch
    {
        Offer.Buy => $"Buy for {_stall.Price}",
        Offer.CantAfford => $"Can’t afford {_stall.Price}",
        _ => _stall.WearsPicked ? "Take it off" : "Put it on",
    };

    public string ButtonTip => _stall.Offer switch
    {
        Offer.Buy => $"Buy for {_stall.Price.ToBonesText()}",
        Offer.CantAfford => $"{_stall.MissingBones} more {(_stall.MissingBones == 1 ? "bone" : "bones")} to go",
        _ => ButtonText,
    };

    private bool CanBuyOrWear => _stall.Offer != Offer.CantAfford;

    [RelayCommand(CanExecute = nameof(CanBuyOrWear))]
    private void BuyOrWear()
    {
        _stall.BuyOrWear();
    }

    [RelayCommand]
    private void AddDebugBones()
    {
        _bones.Add(_settings.DebugBones);
    }

    private void ShowShelf()
    {
        Goods =
        [
            .. _stall.Pieces.Select((info, index) => new PieceGoodsViewModel(info, _stall, _wardrobe, _pictures, index)),
            .. _stall.Costumes.Select((costume, index) => new CostumeGoodsViewModel(costume, _stall, _wardrobe, _pictures, index)),
        ];
        ShowPicked();
    }

    private void ShowPicked()
    {
        Dots = _stall.Picked is { } info ? ColourDotViewModel.For(info, _wardrobe) : [];
        Dog.Refresh();
        Refresh();
    }

    private void Refresh()
    {
        OnPropertyChanged(nameof(BonesCount));
        OnPropertyChanged(nameof(BonesText));
        OnPropertyChanged(nameof(PickedName));
        OnPropertyChanged(nameof(PiecesText));
        OnPropertyChanged(nameof(CanBuy));
        OnPropertyChanged(nameof(IsYours));
        OnPropertyChanged(nameof(ButtonText));
        OnPropertyChanged(nameof(ButtonTip));
        BuyOrWearCommand.NotifyCanExecuteChanged();
        foreach (ShelfTabViewModel shelf in Shelves)
        {
            shelf.Refresh();
        }

        foreach (GoodsViewModel goods in Goods)
        {
            goods.Refresh();
        }

        foreach (ColourDotViewModel dot in Dots)
        {
            dot.Refresh();
        }
    }
}
