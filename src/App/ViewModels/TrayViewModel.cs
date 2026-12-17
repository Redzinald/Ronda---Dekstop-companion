using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Core.Menu;
using Core.Settings;

namespace App.ViewModels;

public partial class TrayViewModel(CurrentUserSettings user, DayNightClock clock) : ObservableObject
{
#if DEBUG
    public const bool IsDebugBuild = true;
#else
    public const bool IsDebugBuild = false;
#endif

    public bool IsMuted => user.Value.IsMuted;

    public bool LooksByTheClock => clock.Forced is null;

    public bool LooksLikeDay => clock.Forced == DayOrNight.Day;

    public bool LooksLikeNight => clock.Forced == DayOrNight.Night;

    [RelayCommand]
    private void ToggleMute()
    {
        user.Change(user.Value with { IsMuted = !IsMuted });
        OnPropertyChanged(nameof(IsMuted));
    }

    [RelayCommand]
    private void FollowTheClock()
    {
        ForceLook(null);
    }

    [RelayCommand]
    private void ForceDay()
    {
        ForceLook(DayOrNight.Day);
    }

    [RelayCommand]
    private void ForceNight()
    {
        ForceLook(DayOrNight.Night);
    }

    private void ForceLook(DayOrNight? look)
    {
        clock.Forced = look;
        OnPropertyChanged(nameof(LooksByTheClock));
        OnPropertyChanged(nameof(LooksLikeDay));
        OnPropertyChanged(nameof(LooksLikeNight));
    }
}
