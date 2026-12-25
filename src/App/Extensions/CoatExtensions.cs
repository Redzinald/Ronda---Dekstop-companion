using Avalonia.Media;
using Avalonia.Media.Immutable;

using Core.Clothes;

namespace App.Extensions;

public static class CoatExtensions
{
    public static IBrush ToBrush(this Coat coat) => new ImmutableSolidColorBrush(Color.FromUInt32(coat switch
    {
        Coat.Silver => 0xFFD3DAE1,
        _ => 0xFF5A6470,
    }));
}
