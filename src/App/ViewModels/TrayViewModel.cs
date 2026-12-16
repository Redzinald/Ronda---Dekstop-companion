using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Core.Settings;

namespace App.ViewModels;

public partial class TrayViewModel(CurrentUserSettings user) : ObservableObject
{
    public bool IsMuted => user.Value.IsMuted;

    [RelayCommand]
    private void ToggleMute()
    {
        user.Change(user.Value with { IsMuted = !IsMuted });
        OnPropertyChanged(nameof(IsMuted));
    }
}
