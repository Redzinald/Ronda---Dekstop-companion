using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;

using Core.Menu;
using Core.Shop;

namespace App.ViewModels.Shop;

public partial class ShopFrontViewModel : ObservableObject
{
    private readonly SnackOrder _order;
    private readonly StallPieces _pieces;
    private readonly StallPictures _pictures;
    private readonly MenuNavigation _navigation;

    public ShopFrontViewModel(SnackOrder order, StallPieces pieces, StallPictures pictures, MenuNavigation navigation)
    {
        _order = order;
        _pieces = pieces;
        _pictures = pictures;
        _navigation = navigation;

        order.Changed += RefreshSnacks;
        pieces.Changed += () => OnPropertyChanged(nameof(Pieces));
    }

    public IReadOnlyList<StallPieceViewModel> Pieces => [.. _pieces.FromBackToFront.Select(piece => new StallPieceViewModel(piece.Spot, _pictures.Of(piece.Info.Piece)))];

    public IImage SnacksPicture => _pictures.OfSnacksFor(_order.Price);

    public int Snacks => _order.Snacks;

    public string SnacksText => _order.Snacks.ToSnacksText();

    public bool CanBuy => _order.CanBuy;

    public string ButtonText => CanBuy ? $"Buy for {_order.Price}" : $"Can’t afford {_order.Price}";

    public string ButtonTip => CanBuy ? $"Buy {SnacksText} for {_order.Price.ToBonesText()}" : _order.MissingBones.ToMissingBonesText();

    private bool CanAskForMore => _order.CanAskForMore;

    private bool CanAskForLess => _order.CanAskForLess;

    [RelayCommand(CanExecute = nameof(CanAskForMore))]
    private void More()
    {
        _order.More();
    }

    [RelayCommand(CanExecute = nameof(CanAskForLess))]
    private void Less()
    {
        _order.Less();
    }

    [RelayCommand(CanExecute = nameof(CanBuy))]
    private void Buy()
    {
        _order.Buy();
    }

    [RelayCommand]
    private void ShowClothing()
    {
        _navigation.Show(ShopPage.Clothing);
    }

    [RelayCommand]
    private void ShowToys()
    {
        _navigation.Show(ShopPage.Toys);
    }

    private void RefreshSnacks()
    {
        OnPropertyChanged(nameof(SnacksPicture));
        OnPropertyChanged(nameof(Snacks));
        OnPropertyChanged(nameof(SnacksText));
        OnPropertyChanged(nameof(CanBuy));
        OnPropertyChanged(nameof(ButtonText));
        OnPropertyChanged(nameof(ButtonTip));
        MoreCommand.NotifyCanExecuteChanged();
        LessCommand.NotifyCanExecuteChanged();
        BuyCommand.NotifyCanExecuteChanged();
    }
}
