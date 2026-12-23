using Avalonia.Media;
using Avalonia.Media.Immutable;

using Core.Clothes;

namespace App.Extensions;

public static class ClothesColourExtensions
{
    public static IBrush ToBrush(this ClothesColour colour) => new ImmutableSolidColorBrush(Color.FromUInt32(colour switch
    {
        ClothesColour.Mustard => 0xFFEFB92F,
        ClothesColour.Charcoal => 0xFF646A73,
        ClothesColour.Gold => 0xFFFFC72E,
        ClothesColour.Silver => 0xFFC9D2DC,
        ClothesColour.Burgundy => 0xFF862440,
        ClothesColour.Navy => 0xFF35508A,
        ClothesColour.Green => 0xFF2C6142,
        ClothesColour.Olive => 0xFF66753A,
        ClothesColour.Yellow => 0xFFF7C325,
        ClothesColour.NeonYellow => 0xFFD8F51E,
        ClothesColour.NeonOrange => 0xFFFF7A1A,
        ClothesColour.Black => 0xFF41464F,
        _ => 0x00000000,
    }));
}
