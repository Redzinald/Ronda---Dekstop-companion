using CommunityToolkit.Mvvm.ComponentModel;

using App.Extensions;

using Core.Clothes;

namespace App.ViewModels.Clothes;

public class PartTagViewModel(ClothesPart part, Wardrobe wardrobe, ClothesBrowser browser) : ObservableObject
{
    public string Name => part.ToText();

    public string Wears => wardrobe.WornOn(part)?.Piece.ToText() ?? "Nothing";

    public string ScreenReaderName => $"{Name}: {Wears}";

    public bool IsSelected => browser.Part == part;

    public void Refresh()
    {
        OnPropertyChanged(string.Empty);
    }
}
