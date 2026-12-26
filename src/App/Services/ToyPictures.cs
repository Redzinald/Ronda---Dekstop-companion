using Avalonia.Media.Imaging;

using App.Extensions;

using Core.Play;

namespace App.Services;

public class ToyPictures
{
    private readonly Dictionary<Toy, Bitmap> _icons = Enum.GetValues<Toy>().ToDictionary(toy => toy, toy => AssetFiles.OpenBitmap($"Menu/{IconOf(toy)}.png"));
    private readonly Dictionary<Toy, Bitmap> _greyIcons;
    private readonly Bitmap _tennisOnTile = AssetFiles.OpenBitmap("Menu/toy_tile_tennis.png");
    private readonly Bitmap _tennisOnCounter = AssetFiles.OpenBitmap("Menu/toy_counter_tennis.png");
    private readonly Bitmap _ropeOnTile = AssetFiles.OpenBitmap("Menu/toy_tile_rope.png");
    private readonly Bitmap _ropeOnCounter = AssetFiles.OpenBitmap("Menu/toy_counter_rope.png");
    private readonly Bitmap _duckOnTile = AssetFiles.OpenBitmap("Menu/toy_tile_duck.png");
    private readonly Bitmap _duckOnCounter = AssetFiles.OpenBitmap("Menu/toy_counter_duck.png");

    public ToyPictures()
    {
        _greyIcons = _icons.ToDictionary(entry => entry.Key, Bitmap (entry) => entry.Value.ToGreyscale());
    }

    public Bitmap ToPlayWith(Toy? toy, bool isOn)
    {
        return (isOn ? _icons : _greyIcons)[toy ?? Toy.TennisBall];
    }

    public Bitmap? OnTile(Toy toy) => toy switch
    {
        Toy.TennisBall => _tennisOnTile,
        Toy.Rope => _ropeOnTile,
        Toy.Duck => _duckOnTile,
        _ => null,
    };

    public Bitmap? OnCounter(Toy toy) => toy switch
    {
        Toy.TennisBall => _tennisOnCounter,
        Toy.Rope => _ropeOnCounter,
        Toy.Duck => _duckOnCounter,
        _ => null,
    };

    private static string IconOf(Toy toy) => toy switch
    {
        Toy.RedBall => "icon_play",
        Toy.TennisBall => "icon_tennis",
        Toy.Rope => "icon_rope",
        Toy.Duck => "icon_duck",
        _ => throw new ArgumentOutOfRangeException(nameof(toy), toy, null),
    };
}
