using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using App.Extensions;

using Core.Clothes;

namespace App.ViewModels.Clothes;

public partial class ColourDotViewModel(ClothesPiece piece, ClothesColour colour, Wardrobe wardrobe) : ObservableObject
{
    public IBrush Brush { get; } = colour.ToBrush();

    public bool IsChosen => wardrobe.ColourOf(piece) == colour;

    public string ScreenReaderName => IsChosen ? $"{piece.ToText()}: {colour.ToText()}, chosen" : $"{piece.ToText()}: {colour.ToText()}";

    public static IReadOnlyList<ColourDotViewModel> For(ClothesInfo info, Wardrobe wardrobe)
    {
        return info.Colours.Count > 1 ? [.. info.Colours.Select(colour => new ColourDotViewModel(info.Piece, colour, wardrobe))] : [];
    }

    public void Refresh()
    {
        OnPropertyChanged(string.Empty);
    }

    [RelayCommand]
    private void Pick()
    {
        wardrobe.PickColour(piece, colour);
    }
}
