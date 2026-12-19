using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Core.Menu;
using Core.Settings;

namespace App.ViewModels;

public partial class TrayViewModel : ObservableObject
{
#if DEBUG
    public const bool IsDebugBuild = true;
#else
    public const bool IsDebugBuild = false;
#endif

    private readonly CurrentUserSettings _user;
    private readonly DayNightClock _clock;

    public TrayViewModel(CurrentUserSettings user, DayNightClock clock)
    {
        _user = user;
        _clock = clock;
        user.Changed += () => OnPropertyChanged(nameof(IsMuted));
        clock.ForcedChanged += () =>
        {
            OnPropertyChanged(nameof(LooksByTheClock));
            OnPropertyChanged(nameof(LooksLikeDay));
            OnPropertyChanged(nameof(LooksLikeNight));
        };
    }

    public bool IsMuted => _user.Value.IsMuted;

    public bool LooksByTheClock => _clock.Forced is null;

    public bool LooksLikeDay => _clock.Forced == DayOrNight.Day;

    public bool LooksLikeNight => _clock.Forced == DayOrNight.Night;

    [RelayCommand]
    private void ToggleMute()
    {
        _user.Change(_user.Value with { IsMuted = !IsMuted });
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
        _clock.Forced = look;
    }
}
