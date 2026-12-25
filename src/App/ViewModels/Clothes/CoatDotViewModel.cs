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

    public string ScreenReaderName => IsChosen ? $"Coat: {coat}, chosen" : $"Coat: {coat}";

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
