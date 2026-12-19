using Avalonia.Media.Imaging;

using Core.Menu.Scene;

namespace App.Services;

public class ScenePictures
{
    private readonly Dictionary<ScenePicture, Bitmap> _pictures = Enum.GetValues<ScenePicture>().ToDictionary(picture => picture, Load);

    public Bitmap Of(ScenePicture picture)
    {
        return _pictures[picture];
    }

    private static Bitmap Load(ScenePicture picture)
    {
        using Stream stream = AssetFiles.Open($"Menu/{FileOf(picture)}.png");
        return new Bitmap(stream);
    }

    private static string FileOf(ScenePicture picture) => picture switch
    {
        ScenePicture.SkyDay => "sky_day",
        ScenePicture.SkyNight => "sky_night",
        ScenePicture.Sun => "sun_day_16f",
        ScenePicture.Clouds => "clouds_day",
        ScenePicture.Stars1 => "stars1_night_6f",
        ScenePicture.Stars2 => "stars2_night_6f",
        ScenePicture.Stars3 => "stars3_night_6f",
        ScenePicture.FallingStar => "falling_star_night",
        ScenePicture.ForegroundDay => "foreground_day",
        ScenePicture.ForegroundNight => "foreground_night",
        ScenePicture.EnergyDay => "energy_day",
        ScenePicture.EnergyNight => "energy_night",
        ScenePicture.GrassDay => "grass_day_24f",
        ScenePicture.GrassNight => "grass_night_24f",
        ScenePicture.Butterflies => "butterflies_day_24f",
        ScenePicture.Fireflies1 => "fireflies1_night",
        ScenePicture.Fireflies2 => "fireflies2_night",
        ScenePicture.SignDay => "sign_day",
        ScenePicture.SignNight => "sign_night",
        _ => throw new ArgumentOutOfRangeException(nameof(picture), picture, null),
    };
}
