using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;

using App.Services;

using Core.Menu;
using Core.Menu.Scene;
using Core.Settings;

namespace App.ViewModels;

public class SceneViewModel : ObservableObject
{
    private readonly LivingScene _scene;
    private readonly SceneClock _clock;
    private readonly RondaSettings _settings;
    private DayOrNight _look;
    private IReadOnlyList<SceneDraw> _draws = [];

    public SceneViewModel(LivingScene scene, SceneClock clock, ScenePictures pictures, RondaSettings settings)
    {
        _scene = scene;
        _clock = clock;
        _settings = settings;
        Pictures = pictures;

        DispatcherTimer timer = new() { Interval = settings.Scene.RedrawInterval };
        timer.Tick += (_, _) => Redraw();
        clock.Changed += () =>
        {
            if (clock.IsMoving)
            {
                timer.Start();
            }
            else
            {
                timer.Stop();
            }

            Redraw();
        };
    }

    public ScenePictures Pictures { get; }

    public IReadOnlyList<SceneDraw> Draws
    {
        get => _draws;
        private set => SetProperty(ref _draws, value);
    }

    public string EnergyText => $"Energy {_settings.Scene.ShownEnergy}%";

    public void Show(DayOrNight look)
    {
        _look = look;
        Redraw();
    }

    private void Redraw()
    {
        Draws = _scene.At(_clock.Seconds, _look, _settings.Scene.ShownEnergy);
    }
}
