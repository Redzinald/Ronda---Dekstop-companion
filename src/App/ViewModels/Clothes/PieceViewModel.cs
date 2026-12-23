using Avalonia.Media;

using CommunityToolkit.Mvvm.Input;

using App.Extensions;
using App.Services;

using Core.Clothes;

namespace App.ViewModels.Clothes;

public partial class PieceViewModel : PlaceViewModel
{
    private readonly ClothesPiece _piece;
    private readonly Wardrobe _wardrobe;
    private readonly ClothesPictures _pictures;

    public PieceViewModel(ClothesInfo info, Wardrobe wardrobe, ClothesPictures pictures, ClothesBrowser browser, int index)
        : base(browser, index)
    {
        _piece = info.Piece;
        _wardrobe = wardrobe;
        _pictures = pictures;
        Dots = info.Colours.Count > 1
            ? [.. info.Colours.Select(colour => new ColourDotViewModel(info.Piece, colour, wardrobe, browser, index))]
            : [];
    }

    public IReadOnlyList<ColourDotViewModel> Dots { get; }

    public bool HasColours => Dots.Count > 0;

    public IImage Picture => _pictures.Of(new ClothesItem(_piece, _wardrobe.ColourOf(_piece)));

    public bool IsWorn => _wardrobe.Wears(_piece);

    public string ScreenReaderName => IsWorn ? $"{_piece.ToText()}, wearing it" : _piece.ToText();

    public override void Refresh()
    {
        base.Refresh();
        foreach (ColourDotViewModel dot in Dots)
        {
            dot.Refresh();
        }
    }

    [RelayCommand]
    private void PutOnOrTakeOff()
    {
        _wardrobe.PutOnOrTakeOff(_piece);
    }
}
