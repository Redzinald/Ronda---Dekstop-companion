using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;

using Core.Tricks;

namespace App.ViewModels.Tricks;

public partial class TrickViewModel(Trick trick, TrickBoard board, IImage photo) : ObservableObject
{
    public string Name { get; } = trick.ToText();

    public IImage Photo { get; } = photo;

    public bool IsSecret => board.IsSecret(trick);

    public bool CanTeach => board.OfferOf(trick) == TrickOffer.Teach;

    public bool HasPrice => board.OfferOf(trick) is TrickOffer.Teach or TrickOffer.CantAfford;

    public string ButtonText => board.OfferOf(trick) switch
    {
        TrickOffer.Teach => $"Teach for {board.PriceOf(trick)}",
        TrickOffer.CantAfford => $"Can’t afford {board.PriceOf(trick)}",
        TrickOffer.Learning => "Learning...",
        TrickOffer.Praise => "Good boy!",
        _ => trick.ToCommandText(),
    };

    public string? ButtonTip => board switch
    {
        { IsTooHungry: true } => "Too hungry for tricks",
        { IsTooTired: true } => "Too tired for tricks",
        _ when board.HasNoWallFor(trick) => "No free wall on this screen",
        _ when board.OfferOf(trick) == TrickOffer.CantAfford => board.MissingBonesFor(trick).ToMissingBonesText(),
        _ when CanTeach => $"{board.TeachChancePercentOf(trick)}% chance to succeed",
        _ => null,
    };

    public string ScreenReaderName => ButtonTip is { } tip ? $"{Name}, {ButtonText}, {tip}" : $"{Name}, {ButtonText}";

    private bool CanPress => board.CanPress(trick);

    public void Refresh()
    {
        OnPropertyChanged(nameof(IsSecret));
        OnPropertyChanged(nameof(CanTeach));
        OnPropertyChanged(nameof(HasPrice));
        OnPropertyChanged(nameof(ButtonText));
        OnPropertyChanged(nameof(ButtonTip));
        OnPropertyChanged(nameof(ScreenReaderName));
        PressCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanPress))]
    private void Press()
    {
        board.Press(trick);
    }
}
