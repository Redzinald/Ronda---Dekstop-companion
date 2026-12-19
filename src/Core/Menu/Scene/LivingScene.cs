using Core.Settings;

namespace Core.Menu.Scene;

public class LivingScene(RondaSettings settings)
{
    public const int Width = 428;
    public const int Height = 236;
    private const int SkyHeight = 216;
    private const int StarsHeight = 144;
    private const int SunSize = 128;
    private const int FallingStarWidth = 68;
    private const int FallingStarHeight = 22;
    private const int EnergyX = 20;
    private const int EnergyY = 152;
    private const int EnergyWidth = 124;
    private const int EnergyHeight = 34;
    private const int GrassY = 152;
    private const int GrassHeight = 84;
    private const int ButterfliesX = 120;
    private const int ButterfliesY = 108;
    private const int ButterfliesWidth = 96;
    private const int ButterfliesHeight = 52;
    private const int FirefliesWidth = 214;
    private const int FirefliesHeight = 120;
    private const int FirefliesX = -6;
    private const int FirefliesDriftX = 12;
    private const int FirefliesY = 110;
    private const int FirefliesDriftY = -8;
    private const int SignX = 12;
    private const int SignWidth = 208;
    private const int SignHeight = 84;

    private static readonly ScenePicture[] StarPictures = [ScenePicture.Stars1, ScenePicture.Stars2, ScenePicture.Stars3];
    private static readonly ScenePicture[] FireflyPictures = [ScenePicture.Fireflies1, ScenePicture.Fireflies2];

    private readonly SceneSettings _scene = settings.Scene;
    private readonly EnergyBar _energyBar = new(settings);

    public (int X, int Y) SunAt(double t)
    {
        double p = (t + _scene.SunStartsAt.TotalSeconds) % _scene.SunTrip.TotalSeconds;
        IReadOnlyList<SunStop> stops = _scene.SunStops;
        int next = 1;
        while (next < stops.Count - 1 && stops[next].Second <= p)
        {
            next++;
        }

        SunStop from = stops[next - 1];
        SunStop to = stops[next];
        double share = (p - from.Second) / (to.Second - from.Second);
        return (ToEven(from.X + ((to.X - from.X) * share)), ToEven(from.Y + ((to.Y - from.Y) * share)));
    }

    public int SunFrame(double t)
    {
        return FrameAt(t, _scene.SunFps, _scene.SunFrames);
    }

    public int SwayFrame(double t)
    {
        return FrameAt(t, _scene.SwayFps, _scene.SwayFrames);
    }

    public int StarFrame(StarLayer layer, double t)
    {
        double cycle = layer.Cycle.TotalSeconds;
        double u = ((t + layer.Offset.TotalSeconds) % cycle) / cycle;
        int frame = 0;
        foreach (StarFlare flare in _scene.StarFlares)
        {
            if (u >= flare.From)
            {
                frame = flare.Frame;
            }
        }

        return frame;
    }

    public IReadOnlyList<SceneDraw> At(double t, DayOrNight look, int energy)
    {
        bool day = look == DayOrNight.Day;
        List<SceneDraw> draws = [new SceneSprite(day ? ScenePicture.SkyDay : ScenePicture.SkyNight, 0, 0, 0, Width, SkyHeight)];
        if (day)
        {
            (int sunX, int sunY) = SunAt(t);
            draws.Add(new SceneSprite(ScenePicture.Sun, SunFrame(t), sunX, sunY, SunSize, SunSize));
            draws.Add(new SceneSprite(ScenePicture.Clouds, 0, 0, 0, Width, SkyHeight));
        }
        else
        {
            for (int layer = 0; layer < StarPictures.Length; layer++)
            {
                draws.Add(new SceneSprite(StarPictures[layer], StarFrame(_scene.StarLayers[layer], t), 0, 0, Width, StarsHeight));
            }

            foreach (FallingStarPath star in _scene.FallingStars)
            {
                if (star.PositionAt(t, _scene.FallingStarFadeInShare) is { } at)
                {
                    draws.Add(new SceneSprite(ScenePicture.FallingStar, 0, Round(at.X), Round(at.Y), FallingStarWidth, FallingStarHeight, star.OpacityAt(t, _scene.FallingStarFadeInShare)));
                }
            }
        }

        draws.Add(new SceneSprite(day ? ScenePicture.ForegroundDay : ScenePicture.ForegroundNight, 0, 0, 0, Width, Height));
        draws.Add(new SceneSprite(day ? ScenePicture.EnergyDay : ScenePicture.EnergyNight, 0, EnergyX, EnergyY, EnergyWidth, EnergyHeight));
        draws.AddRange(_energyBar.Blocks(energy));
        draws.Add(new SceneSprite(day ? ScenePicture.GrassDay : ScenePicture.GrassNight, SwayFrame(t), 0, GrassY, Width, GrassHeight));
        if (day)
        {
            draws.Add(new SceneSprite(ScenePicture.Butterflies, SwayFrame(t), ButterfliesX, ButterfliesY, ButterfliesWidth, ButterfliesHeight));
        }
        else
        {
            for (int layer = 0; layer < FireflyPictures.Length; layer++)
            {
                double glow = _scene.Fireflies[layer].At(t);
                int x = Round(FirefliesX + (FirefliesDriftX * glow));
                int y = Round(FirefliesY + (FirefliesDriftY * glow));
                double opacity = _scene.FirefliesDimmest + ((1 - _scene.FirefliesDimmest) * glow);
                draws.Add(new SceneSprite(FireflyPictures[layer], 0, x, y, FirefliesWidth, FirefliesHeight, opacity));
                draws.Add(new SceneSprite(FireflyPictures[layer], 0, x + FirefliesWidth, y, FirefliesWidth, FirefliesHeight, opacity));
            }
        }

        draws.Add(new SceneSprite(day ? ScenePicture.SignDay : ScenePicture.SignNight, 0, SignX, 0, SignWidth, SignHeight));
        return draws;
    }

    private static int FrameAt(double t, double fps, int frames)
    {
        return (int)(Math.Floor(t * fps) % frames);
    }

    private static int Round(double value)
    {
        return (int)Math.Round(value, MidpointRounding.ToEven);
    }

    private static int ToEven(double value)
    {
        return 2 * Round(value / 2);
    }
}
