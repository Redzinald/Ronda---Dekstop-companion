using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;
using App.ViewModels.Clothes;

using Core.Clothes;
using Core.ClothesCollect;
using Core.Ground;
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
    private readonly ClothesShow _show;
    private readonly RondaSettings _settings;
    private IReadOnlyList<GoodsViewModel> _goods = [];
    private IReadOnlyList<ColourDotViewModel> _dots = [];

    public ShopViewModel(ShopStall stall, Bones bones, Wardrobe wardrobe, ClothesPictures pictures, MenuDogFactory dogs, ClothesShow show, RondaSettings settings)
    {
        _stall = stall;
        _bones = bones;
        _wardrobe = wardrobe;
        _pictures = pictures;
        _show = show;
        _settings = settings;
        Dog = dogs.DogOn(MenuTab.Shop, Facing.Right, () => stall.TriesOn);
        Row = new RowViewModel(stall.Pager);
        Shelves =
        [
            .. ShopShelves.All.Select((shelf, index) => new ShelfTabViewModel(shelf, stall, index)),
            new ShelfTabViewModel(null, stall, ShopShelves.All.Count),
        ];

        stall.ShelfChanged += ShowShelf;
        stall.PickedChanged += ShowPicked;
        stall.Bought += items => Bought?.Invoke(items);
        stall.Pager.Shifted += Refresh;
        bones.Changed += Refresh;
        wardrobe.Changed += Refresh;
        wardrobe.Changed += Dog.Refresh;
        ShowShelf();
    }

    public event Action<IReadOnlyList<ClothesItem>>? Bought;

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

    public string? PickedName => _stall.PickedCostume?.Name.ToText() ?? _stall.Picked?.Piece.ToFullText();

    public string? PiecesText => _stall.PickedCostume is { } costume ? costume.ToOwnedText(_wardrobe.CountOwned(costume)) : null;

    public bool HasPicked => _stall.HasPicked;

    public bool IsSoldOut => _stall.IsSoldOut;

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
        Offer.CantAfford => _stall.MissingBones.ToMissingBonesText(),
        _ => ButtonText,
    };

    private bool CanBuyOrWear => _stall.Offer != Offer.CantAfford;

    public void ShowCollected(IReadOnlyList<ClothesItem> items, Coordinates button, SpaceWithoutTaskbar workArea, double scale)
    {
        _show.Add(items, button, workArea, scale);
    }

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
            .. _stall.Costumes.Select((costume, index) => new CostumeGoodsViewModel(costume, _stall, _pictures, index)),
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
        OnPropertyChanged(nameof(PickedName));
        OnPropertyChanged(nameof(PiecesText));
        OnPropertyChanged(nameof(HasPicked));
        OnPropertyChanged(nameof(IsSoldOut));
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
