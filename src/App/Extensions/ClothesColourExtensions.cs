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
        ClothesColour.Woodland => 0xFF74803F,
        ClothesColour.Desert => 0xFFD9BD88,
        ClothesColour.Arctic => 0xFFEAF0F5,
        ClothesColour.Steel => 0xFFB9C3CC,
        ClothesColour.Tan => 0xFFC69B62,
        ClothesColour.Cream => 0xFFE9E2D0,
        ClothesColour.Red => 0xFFD3202B,
        ClothesColour.Brown => 0xFF7A451F,
        ClothesColour.Lime => 0xFFA6F52C,
        ClothesColour.Cyan => 0xFF2FDCF5,
        ClothesColour.Blue => 0xFF2F7BF0,
        ClothesColour.Pink => 0xFFFF62B8,
        ClothesColour.White => 0xFFF6F8FB,
        ClothesColour.Orange => 0xFFF07D1C,
        ClothesColour.Beige => 0xFFDCC59A,
        _ => 0x00000000,
    }));
}
