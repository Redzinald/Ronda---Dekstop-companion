using CommunityToolkit.Mvvm.ComponentModel;

using Core.Energy;
using Core.Settings;

namespace App.ViewModels;

public class SettingsViewModel(CurrentUserSettings user) : ObservableObject
{
    public IReadOnlyList<EnergyOption> EnergyOptions { get; } =
    [
        new(EnergyLevel.Strong, "Strong", "Long walks across the screen, hardly any breaks"),
        new(EnergyLevel.High, "High", "Long walks, often"),
        new(EnergyLevel.Medium, "Medium", "Medium walks, now and then"),
        new(EnergyLevel.Low, "Low", "Short walks, about once a minute"),
        new(EnergyLevel.VeryLow, "Very low", "A few steps every few minutes"),
    ];

    public EnergyOption SelectedEnergy
    {
        get => EnergyOptions.First(option => option.Level == user.Value.Energy);
        set
        {
            user.Change(user.Value with { Energy = value.Level });
            OnPropertyChanged();
        }
    }
}
