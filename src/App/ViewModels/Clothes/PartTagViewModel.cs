using CommunityToolkit.Mvvm.ComponentModel;

using App.Extensions;

using Core.Clothes;

namespace App.ViewModels.Clothes;

public class PartTagViewModel(ClothesPart part, Wardrobe wardrobe, ClothesBrowser browser) : ObservableObject
{
    private const string Nothing = "Nothing";

    public string Name => part.ToText();

    public string Wears => wardrobe.WornOn(part)?.Piece.ToTagText() ?? Nothing;

    public string ScreenReaderName => $"{Name}: {wardrobe.WornOn(part)?.Piece.ToText() ?? Nothing}";

    public bool IsSelected => browser.Part == part;

    public void Refresh()
    {
        OnPropertyChanged(string.Empty);
    }
}
