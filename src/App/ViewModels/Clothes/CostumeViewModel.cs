using Avalonia.Media;

using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;

using Core.Clothes;

namespace App.ViewModels.Clothes;

public partial class CostumeViewModel(Costume costume, Wardrobe wardrobe, ClothesPictures pictures, ClothesBrowser browser, int index)
    : PlaceViewModel(browser, index)
{
    public IImage Picture { get; } = pictures.Of(costume.Name);

    public string Name { get; } = costume.Name.ToText();

    public bool IsWorn => wardrobe.Wears(costume);

    public string ScreenReaderName => IsWorn ? $"{Name}, wearing it" : Name;

    [RelayCommand]
    private void PutOn()
    {
        wardrobe.PutOn(costume);
    }
}
