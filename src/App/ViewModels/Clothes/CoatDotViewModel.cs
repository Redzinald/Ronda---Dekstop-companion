using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;

using Core.Clothes;

namespace App.ViewModels.Clothes;

public partial class CoatDotViewModel(Coat coat, CoatChoice choice) : ObservableObject
{
    public IBrush Brush { get; } = coat.ToBrush();

    public bool IsChosen => choice.Coat == coat;

    public string ScreenReaderName => IsChosen ? $"Coat: {Name}, chosen" : $"Coat: {Name}";

    private string Name => coat switch
    {
        Coat.Silver => "Black",
        _ => "Blue",
    };

    public void Refresh()
    {
        OnPropertyChanged(string.Empty);
    }

    [RelayCommand]
    private void Pick()
    {
        choice.Pick(coat);
    }
}
