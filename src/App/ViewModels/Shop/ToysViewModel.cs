using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;
using App.ViewModels.Clothes;

using Core.Animation;
using Core.Clothes;
using Core.Menu;
using Core.Pet;
using Core.Shop;

namespace App.ViewModels.Shop;

public partial class ToysViewModel : ObservableObject
{
    private readonly ToyStall _stall;
    private readonly ToyPictures _pictures;

    public ToysViewModel(ToyStall stall, ToyPictures pictures, Wardrobe wardrobe, MenuDogFactory dogs)
    {
        _stall = stall;
        _pictures = pictures;
        Dog = dogs.DogOn(MenuTab.Shop, Facing.Right, () => wardrobe.Worn, () => ClipNames.WaitFeetLoop);

        stall.Changed += Refresh;
        wardrobe.Changed += Dog.Refresh;
    }

    public MenuDogViewModel Dog { get; }

    public IReadOnlyList<ToyGoodsViewModel> Goods => [.. _stall.Toys.Select(toy => new ToyGoodsViewModel(toy, _stall, _pictures))];

    public string? PickedName => _stall.Picked?.ToText();

    public IImage? OnCounter => _stall.Picked is { } toy ? _pictures.OnCounter(toy) : null;

    public bool HasPicked => _stall.Picked is not null;

    public bool IsSoldOut => _stall.IsSoldOut;

    public bool CanBuy => _stall.Offer == Offer.Buy;

    public bool IsYours => _stall.Offer == Offer.Yours;

    public string ButtonText => _stall.Offer switch
    {
        Offer.Buy => $"Buy for {_stall.Price}",
        Offer.CantAfford => $"Can’t afford {_stall.Price}",
        _ => "It’s yours!",
    };

    public string ButtonTip => _stall.Offer switch
    {
        Offer.Buy => $"Buy for {_stall.Price.ToBonesText()}",
        Offer.CantAfford => _stall.MissingBones.ToMissingBonesText(),
        _ => ButtonText,
    };

    [RelayCommand(CanExecute = nameof(CanBuy))]
    private void Buy()
    {
        _stall.Buy();
    }

    private void Refresh()
    {
        OnPropertyChanged(string.Empty);
        BuyCommand.NotifyCanExecuteChanged();
    }
}
