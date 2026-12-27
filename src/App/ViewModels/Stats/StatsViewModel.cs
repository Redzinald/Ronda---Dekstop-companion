using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;
using App.ViewModels.Clothes;

using Core.Clothes;
using Core.Menu;
using Core.Menu.Scene;
using Core.Pet;
using Core.Settings;
using Core.Stats;

namespace App.ViewModels.Stats;

public partial class StatsViewModel : ObservableObject
{
    private const int FirstSlotX = 318;
    private const int FoodSlotY = 464;
    private const int EnergySlotY = 506;
    private const int MoodSlotY = 548;
    private const int BondSlotY = 590;

    private readonly CurrentStats _current;
    private readonly DebugStats _debug;
    private readonly EnergyBar _bar;
    private readonly RondaSettings _settings;
    private DogStats _stats;

    public StatsViewModel(CurrentStats current, Meters meters, DebugStats debug, EnergyBar bar, Wardrobe wardrobe, MenuDogFactory dogs, ScenePictures pictures, RondaSettings settings)
    {
        _current = current;
        _debug = debug;
        _bar = bar;
        _settings = settings;
        _stats = current.Value;
        Pictures = pictures;
        Dog = dogs.DogOn(MenuTab.Stats, Facing.Right, () => _stats.IsGrown ? wardrobe.Worn : [], () => StatsPose.ClipFor(_stats, settings));

        meters.Changed += Refresh;
        wardrobe.Changed += Dog.Refresh;
    }

    public MenuDogViewModel Dog { get; }

    public ScenePictures Pictures { get; }

    public bool IsGrown => _stats.IsGrown;

    public bool ShowsPuppyDate => !_stats.CameGrown;

    public string AgeText => _stats.ToAgeText();

    public string GrowingText => _stats.ToGrowingText();

    public string CameOnText => _stats.CameOn.ToDayText();

    public string GrownOnText => _stats.GrownOn.ToDayText();

    public int CameOnTop => MeasuringPost.DateTop(_settings.PuppyHeightCm);

    public int GrownOnTop => MeasuringPost.DateTop(_settings.GrownHeightCm);

    public int ArmTop => MeasuringPost.ArmTop(IsGrown ? _settings.GrownHeightCm : _settings.PuppyHeightCm);

    public int ArmWidth => IsGrown ? MeasuringPost.GrownArmWidth : MeasuringPost.PuppyArmWidth;

    public string FoodText => _stats.ToFoodText(_bar.LevelOf(_stats.Food));

    public string EnergyText => _stats.ToEnergyText(_bar.LevelOf(_stats.Energy));

    public string MoodText => _stats.ToMoodText(_bar.LevelOf(_stats.Mood));

    public string BondText => _stats.ToBondText();

    public string FoodTip => _stats.ToFoodTip(_bar.LevelOf(_stats.Food), _settings);

    public string EnergyTip => _stats.ToEnergyTip(_bar.LevelOf(_stats.Energy), _settings);

    public string MoodTip => _stats.ToMoodTip(_bar.LevelOf(_stats.Mood), _settings);

    public string BondTip => _stats.ToBondTip(_settings);

    public IReadOnlyList<SceneDraw> Slots =>
    [
        .. EnergyBar.Blocks(_stats.Food, _bar.ColorsFor(_stats.Food), FirstSlotX, FoodSlotY),
        .. EnergyBar.Blocks(_stats.Energy, _bar.ColorsFor(_stats.Energy), FirstSlotX, EnergySlotY),
        .. EnergyBar.Blocks(_stats.Mood, _bar.ColorsFor(_stats.Mood), FirstSlotX, MoodSlotY),
        .. EnergyBar.Blocks(_stats.Bond, EnergyBar.BondColors, FirstSlotX, BondSlotY),
    ];

    [RelayCommand]
    private void SetNextDebugStats()
    {
        _debug.SetNext();
    }

    private void Refresh()
    {
        DogStats stats = _current.Value;
        if (stats == _stats)
        {
            return;
        }

        _stats = stats;
        Dog.Refresh();
        OnPropertyChanged(string.Empty);
    }
}
