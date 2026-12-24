using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;

using App.Extensions;
using App.Services;

using Core.Menu;
using Core.Menu.Scene;
using Core.Settings;
using Core.Shop;
using Core.Snacks;
using Core.Stats;

namespace App.ViewModels;

public class SceneViewModel : ObservableObject
{
    private readonly LivingScene _scene;
    private readonly SceneClock _clock;
    private readonly Bones _bones;
    private readonly SnackStock _snacks;
    private int _energy;
    private DayOrNight _look;
    private IReadOnlyList<SceneDraw> _draws = [];

    public SceneViewModel(LivingScene scene, SceneClock clock, ScenePictures pictures, Bones bones, SnackStock snacks, Meters meters, RondaSettings settings)
    {
        _scene = scene;
        _clock = clock;
        _bones = bones;
        _snacks = snacks;
        _energy = (int)meters.Energy;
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
        meters.Changed += () =>
        {
            if (_energy != (int)meters.Energy)
            {
                _energy = (int)meters.Energy;
                OnPropertyChanged(nameof(EnergyText));
                Redraw();
            }
        };
        bones.Changed += () =>
        {
            OnPropertyChanged(nameof(BonesCount));
            OnPropertyChanged(nameof(BonesText));
        };
        snacks.Changed += () =>
        {
            OnPropertyChanged(nameof(SnacksCount));
            OnPropertyChanged(nameof(SnacksText));
        };
    }

    public ScenePictures Pictures { get; }

    public IReadOnlyList<SceneDraw> Draws
    {
        get => _draws;
        private set => SetProperty(ref _draws, value);
    }

    public string EnergyText => $"Energy {_energy}%";

    public int BonesCount => _bones.Count;

    public string BonesText => $"You have {_bones.Count.ToBonesText()}";

    public int SnacksCount => _snacks.Count;

    public string SnacksText => $"You have {_snacks.Count.ToSnacksText()}";

    public void Show(DayOrNight look)
    {
        _look = look;
        Redraw();
    }

    private void Redraw()
    {
        IReadOnlyList<SceneDraw> draws = _scene.At(_clock.Seconds, _look, _energy);
        if (!draws.SequenceEqual(_draws))
        {
            Draws = draws;
        }
    }
}
