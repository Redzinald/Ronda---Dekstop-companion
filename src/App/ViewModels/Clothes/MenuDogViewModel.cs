using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;

using App.Controls;
using App.Services;

using Core.Animation;
using Core.Clothes;
using Core.Menu;
using Core.Menu.Scene;
using Core.Pet;
using Core.Settings;

namespace App.ViewModels.Clothes;

public class MenuDogViewModel : ObservableObject
{
    private readonly MenuTab _tab;
    private readonly Facing _facing;
    private readonly Func<IReadOnlyList<ClothesItem>> _wears;
    private readonly SceneClock _clock;
    private readonly ClipCatalog _clips;
    private readonly DogDresser _dresser;
    private readonly MenuNavigation _navigation;
    private readonly DispatcherTimer _timer;
    private DogLook _look;
    private int _frame;

    public MenuDogViewModel(MenuTab tab, Facing facing, Func<IReadOnlyList<ClothesItem>> wears, SceneClock clock, ClipCatalog clips, DogDresser dresser, MenuNavigation navigation, RondaSettings settings)
    {
        _tab = tab;
        _facing = facing;
        _wears = wears;
        _clock = clock;
        _clips = clips;
        _dresser = dresser;
        _navigation = navigation;
        _look = LookNow();

        _timer = new DispatcherTimer { Interval = settings.Scene.RedrawInterval };
        _timer.Tick += (_, _) => ShowNextFrame();
        clock.Changed += AnimateWhileShown;
        navigation.Changed += AnimateWhileShown;
    }

    public DogLook Look
    {
        get => _look;
        private set => SetProperty(ref _look, value);
    }

    public void Refresh()
    {
        Look = LookNow();
    }

    private void AnimateWhileShown()
    {
        _timer.IsEnabled = _clock.IsMoving && _navigation.Tab == _tab;
        Refresh();
    }

    private void ShowNextFrame()
    {
        if (_clips.FrameAt(ClipNames.IdleLoop, _clock.Seconds) != _frame)
        {
            Refresh();
        }
    }

    private DogLook LookNow()
    {
        _frame = _clips.FrameAt(ClipNames.IdleLoop, _clock.Seconds);
        return _dresser.LookOf(ClipNames.IdleLoop, _frame, _facing, _wears());
    }
}
