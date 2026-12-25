using App.Services;

using Core.Animation;
using Core.Clothes;
using Core.Menu;
using Core.Menu.Scene;
using Core.Pet;
using Core.Settings;

namespace App.ViewModels.Clothes;

public class MenuDogFactory(SceneClock clock, ClipCatalog clips, DogDresser dresser, CoatChoice coat, MenuNavigation navigation, RondaSettings settings)
{
    public MenuDogViewModel DogOn(MenuTab tab, Facing facing, Func<IReadOnlyList<ClothesItem>> wears, Func<string>? clip = null)
    {
        return new MenuDogViewModel(tab, facing, wears, clip ?? (() => ClipNames.IdleLoop), clock, clips, dresser, coat, navigation, settings);
    }
}
