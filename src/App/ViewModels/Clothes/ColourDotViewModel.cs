using Avalonia.Media;

using CommunityToolkit.Mvvm.Input;

using App.Extensions;

using Core.Clothes;

namespace App.ViewModels.Clothes;

public partial class ColourDotViewModel(ClothesPiece piece, ClothesColour colour, Wardrobe wardrobe, ClothesBrowser browser, int index)
    : PlaceViewModel(browser, index)
{
    public IBrush Brush { get; } = colour.ToBrush();

    public bool IsChosen => wardrobe.ColourOf(piece) == colour;

    public string ScreenReaderName => IsChosen ? $"{piece.ToText()}: {colour.ToText()}, chosen" : $"{piece.ToText()}: {colour.ToText()}";

    [RelayCommand]
    private void Pick()
    {
        wardrobe.PickColour(piece, colour);
    }
}
