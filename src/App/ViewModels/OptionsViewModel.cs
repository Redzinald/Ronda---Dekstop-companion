using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Services;

using Core.Settings;
using Core.Sound;

namespace App.ViewModels;

public partial class OptionsViewModel : ObservableObject
{
    private readonly CurrentUserSettings _user;
    private readonly SoundChooser _chooser;
    private readonly SoundPlayer _sounds;
    private readonly StartWithWindows _startWithWindows;

    public OptionsViewModel(CurrentUserSettings user, SoundChooser chooser, SoundPlayer sounds, StartWithWindows startWithWindows)
    {
        _user = user;
        _chooser = chooser;
        _sounds = sounds;
        _startWithWindows = startWithWindows;
        user.Changed += () =>
        {
            OnPropertyChanged(string.Empty);
            PlayTestBarkCommand.NotifyCanExecuteChanged();
        };
    }

    public double Volume
    {
        get => _user.Value.Volume;
        set => _user.Change(_user.Value with { Volume = (int)Math.Round(value) });
    }

    public string VolumeText => $"{_user.Value.Volume}%";

    public bool IsMuted
    {
        get => _user.Value.IsMuted;
        set => _user.Change(_user.Value with { IsMuted = value });
    }

    public bool QuietInFullscreen
    {
        get => _user.Value.QuietInFullscreen;
        set => _user.Change(_user.Value with { QuietInFullscreen = value });
    }

    public bool QuietDuringCalls
    {
        get => _user.Value.QuietDuringCalls;
        set => _user.Change(_user.Value with { QuietDuringCalls = value });
    }

    public bool WalksAround
    {
        get => _user.Value.WalksAround;
        set => _user.Change(_user.Value with { WalksAround = value });
    }

    public bool GrabsWindows
    {
        get => _user.Value.GrabsWindows;
        set => _user.Change(_user.Value with { GrabsWindows = value });
    }

    public bool StartsWithWindows
    {
        get => _user.Value.StartsWithWindows;
        set => _startWithWindows.Change(value);
    }

    private bool CanPlayTestBark => _chooser.CanPlay;

    [RelayCommand(CanExecute = nameof(CanPlayTestBark))]
    private void PlayTestBark()
    {
        _sounds.Play(_chooser.TestBark());
    }
}
