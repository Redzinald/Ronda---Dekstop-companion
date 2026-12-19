using Core.Menu;
using Core.Menu.Scene;
using Core.Settings;

namespace Tests.Menu.Scene;

public class LivingSceneTests
{
    private const int Precision = 9;

    private static readonly RondaSettings Settings = new();
    private static readonly SceneSettings Scene = Settings.Scene;
    private static readonly FallingStarPath StarA = Scene.FallingStars[0];
    private static readonly FallingStarPath StarB = Scene.FallingStars[1];

    private readonly LivingScene _scene = new(Settings);

    [Theory]
    [InlineData(0, 154, -40, 0)]
    [InlineData(1.6, 164, -40, 6)]
    [InlineData(2.35, 170, -42, 9)]
    [InlineData(3.1, 174, -42, 12)]
    [InlineData(6, 192, -42, 8)]
    [InlineData(10.6, 222, -44, 10)]
    [InlineData(17, 264, -42, 4)]
    [InlineData(31, 368, 48, 12)]
    public void MovesTheSunAlongItsPathOnEvenPixels(double t, int x, int y, int frame)
    {
        Assert.Equal((x, y), _scene.SunAt(t));
        Assert.Equal(frame, _scene.SunFrame(t));
    }

    [Theory]
    [InlineData(33, -96, 104)]
    [InlineData(37, -60, 60)]
    [InlineData(32.999, 380, 88)]
    public void StartsTheSunTripAgainWithoutAJump(double t, int x, int y)
    {
        Assert.Equal((x, y), _scene.SunAt(t));
    }

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(1.6, 0, 4, 1)]
    [InlineData(2.35, 2, 1, 0)]
    [InlineData(3.1, 1, 0, 0)]
    [InlineData(6, 0, 0, 1)]
    [InlineData(10.6, 0, 0, 0)]
    [InlineData(17, 0, 0, 0)]
    [InlineData(31, 0, 0, 0)]
    public void FlaresEachStarLayerOnItsOwnCycle(double t, int stars1, int stars2, int stars3)
    {
        Assert.Equal(stars1, _scene.StarFrame(Scene.StarLayers[0], t));
        Assert.Equal(stars2, _scene.StarFrame(Scene.StarLayers[1], t));
        Assert.Equal(stars3, _scene.StarFrame(Scene.StarLayers[2], t));
    }

    [Theory]
    [InlineData(0.399, 0)]
    [InlineData(0.40, 1)]
    [InlineData(0.43, 2)]
    [InlineData(0.46, 3)]
    [InlineData(0.49, 4)]
    [InlineData(0.52, 1)]
    [InlineData(0.55, 5)]
    [InlineData(0.58, 1)]
    [InlineData(0.619, 1)]
    [InlineData(0.62, 0)]
    [InlineData(0.99, 0)]
    public void FlaresThroughTheFramesInTheTable(double u, int frame)
    {
        StarLayer tenSeconds = new(TimeSpan.FromSeconds(10), TimeSpan.Zero);

        Assert.Equal(frame, _scene.StarFrame(tenSeconds, (u * 10) + 0.0000001));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2.35)]
    [InlineData(3.1)]
    [InlineData(6)]
    [InlineData(17)]
    [InlineData(31)]
    public void ShowsNoStarAWhenItIsNotFalling(double t)
    {
        Assert.Null(StarA.PositionAt(t, Scene.FallingStarFadeInShare));
    }

    [Theory]
    [InlineData(1.6)]
    [InlineData(10.6)]
    public void MovesStarAInSteps(double t)
    {
        ScenePoint? at = StarA.PositionAt(t, Scene.FallingStarFadeInShare);

        Assert.NotNull(at);
        Assert.Equal(110, at.X, Precision);
        Assert.Equal(85, at.Y, Precision);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1.6)]
    [InlineData(2.35)]
    [InlineData(3.1)]
    [InlineData(10.6)]
    [InlineData(17)]
    [InlineData(31)]
    public void ShowsNoStarBWhenItIsNotFalling(double t)
    {
        Assert.Null(StarB.PositionAt(t, Scene.FallingStarFadeInShare));
    }

    [Fact]
    public void MovesStarBInSteps()
    {
        ScenePoint? at = StarB.PositionAt(6, Scene.FallingStarFadeInShare);

        Assert.NotNull(at);
        Assert.Equal(316, at.X, Precision);
        Assert.Equal(-7.5, at.Y, Precision);
    }

    [Theory]
    [InlineData(1.2 + 0.045, 0.5)]
    [InlineData(1.2 + 0.09, 1)]
    [InlineData(1.2 + 0.54, 1)]
    [InlineData(1.2 + 0.72, 0.5)]
    [InlineData(1.2 + 0.9, 0)]
    [InlineData(1.2 + 9 + 0.72, 0.5)]
    public void FadesStarAInQuicklyAndOutAfterItIsFullyVisible(double t, double opacity)
    {
        Assert.Equal(opacity, StarA.OpacityAt(t, Scene.FallingStarFadeInShare), 6);
    }

    [Theory]
    [InlineData(5.5 + 0.98, 0.75)]
    [InlineData(5.5 + 1.12, 0.5)]
    [InlineData(5.5 + 1.4, 0)]
    public void KeepsStarBAtItsEndWhileItFades(double t, double opacity)
    {
        ScenePoint? at = StarB.PositionAt(t, Scene.FallingStarFadeInShare);

        Assert.Equal(opacity, StarB.OpacityAt(t, Scene.FallingStarFadeInShare), 6);
        if (opacity > 0)
        {
            Assert.Equal(new ScenePoint(276, 0), at);
        }
        else
        {
            Assert.Null(at);
        }
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1.8, 0.5)]
    [InlineData(3.6, 1)]
    [InlineData(7.2, 0)]
    public void GlowsAndDriftsTheFirstFireflies(double t, double glow)
    {
        Assert.Equal(glow, Scene.Fireflies[0].At(t), Precision);
    }

    [Theory]
    [InlineData(1.4, 0)]
    [InlineData(2.75, 0.5)]
    [InlineData(4.1, 1)]
    public void GlowsAndDriftsTheSecondFirefliesTheOtherWay(double t, double glow)
    {
        Assert.Equal(glow, Scene.Fireflies[1].At(t), Precision);
    }

    [Theory]
    [InlineData(0, -6, 110, 0.15)]
    [InlineData(3.6, 6, 102, 1)]
    public void PlacesTheFirefliesTwiceSideBySide(double t, int x, int y, double opacity)
    {
        SceneSprite[] fireflies = [.. Sprites(_scene.At(t, DayOrNight.Night, 70)).Where(sprite => sprite.Picture == ScenePicture.Fireflies1)];

        Assert.Equal(2, fireflies.Length);
        Assert.Equal(new SceneSprite(ScenePicture.Fireflies1, 0, x, y, 214, 120, opacity), fireflies[0] with { Opacity = Math.Round(fireflies[0].Opacity, Precision) });
        Assert.Equal(x + 214, fireflies[1].X);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2.9, 23)]
    [InlineData(3.0, 0)]
    [InlineData(1.6, 12)]
    public void SwaysTheGrassAndTheButterfliesAtEightFramesASecond(double t, int frame)
    {
        Assert.Equal(frame, _scene.SwayFrame(t));
    }

    [Fact]
    public void DrawsTheDayLayersFromBackToFront()
    {
        ScenePicture[] pictures = [.. Sprites(_scene.At(0, DayOrNight.Day, 70)).Select(sprite => sprite.Picture)];

        Assert.Equal(
            [ScenePicture.SkyDay, ScenePicture.Sun, ScenePicture.Clouds, ScenePicture.ForegroundDay, ScenePicture.EnergyDay, ScenePicture.GrassDay, ScenePicture.Butterflies, ScenePicture.SignDay],
            pictures);
    }

    [Fact]
    public void DrawsTheNightLayersFromBackToFront()
    {
        ScenePicture[] pictures = [.. Sprites(_scene.At(1.6, DayOrNight.Night, 70)).Select(sprite => sprite.Picture)];

        Assert.Equal(
            [
                ScenePicture.SkyNight, ScenePicture.Stars1, ScenePicture.Stars2, ScenePicture.Stars3, ScenePicture.FallingStar,
                ScenePicture.ForegroundNight, ScenePicture.EnergyNight, ScenePicture.GrassNight,
                ScenePicture.Fireflies1, ScenePicture.Fireflies1, ScenePicture.Fireflies2, ScenePicture.Fireflies2, ScenePicture.SignNight,
            ],
            pictures);
    }

    [Fact]
    public void DrawsTheEnergyBarBetweenTheSignAndTheGrass()
    {
        IReadOnlyList<SceneDraw> draws = _scene.At(0, DayOrNight.Day, 70);
        int sign = IndexOf(draws, ScenePicture.EnergyDay);
        int grass = IndexOf(draws, ScenePicture.GrassDay);

        SceneDraw[] bar = [.. draws.Skip(sign + 1).Take(grass - sign - 1)];
        Assert.Equal(14, bar.Length);
        Assert.All(bar, draw => Assert.IsType<SceneBlock>(draw));
    }

    [Fact]
    public void PlacesTheSunTheCloudsAndTheButterfliesWhereTheTableSays()
    {
        SceneSprite[] sprites = [.. Sprites(_scene.At(6, DayOrNight.Day, 70))];

        Assert.Contains(new SceneSprite(ScenePicture.Sun, 8, 192, -42, 128, 128), sprites);
        Assert.Contains(new SceneSprite(ScenePicture.Clouds, 0, 0, 0, 428, 216), sprites);
        Assert.Contains(new SceneSprite(ScenePicture.GrassDay, 0, 0, 152, 428, 84), sprites);
        Assert.Contains(new SceneSprite(ScenePicture.Butterflies, 0, 120, 108, 96, 52), sprites);
        Assert.Contains(new SceneSprite(ScenePicture.EnergyDay, 0, 20, 152, 124, 34), sprites);
        Assert.Contains(new SceneSprite(ScenePicture.SignDay, 0, 12, 0, 208, 84), sprites);
    }

    [Fact]
    public void RoundsTheFallingStarToWholePixelsLikeTheMotionPicture()
    {
        SceneSprite star = Sprites(_scene.At(6, DayOrNight.Night, 70)).Single(sprite => sprite.Picture == ScenePicture.FallingStar);

        Assert.Equal((316, -8), (star.X, star.Y));
        Assert.Equal((68, 22), (star.Width, star.Height));
    }

    [Fact]
    public void LeavesTheSunAndTheButterfliesOutAtNightAndTheStarsByDay()
    {
        ScenePicture[] night = [.. Sprites(_scene.At(1.6, DayOrNight.Night, 70)).Select(sprite => sprite.Picture)];
        ScenePicture[] day = [.. Sprites(_scene.At(1.6, DayOrNight.Day, 70)).Select(sprite => sprite.Picture)];

        Assert.DoesNotContain(ScenePicture.Sun, night);
        Assert.DoesNotContain(ScenePicture.Butterflies, night);
        Assert.DoesNotContain(ScenePicture.Stars1, day);
        Assert.DoesNotContain(ScenePicture.FallingStar, day);
        Assert.DoesNotContain(ScenePicture.Fireflies1, day);
    }

    private static IEnumerable<SceneSprite> Sprites(IEnumerable<SceneDraw> draws)
    {
        return draws.OfType<SceneSprite>();
    }

    private static int IndexOf(IReadOnlyList<SceneDraw> draws, ScenePicture picture)
    {
        for (int i = 0; i < draws.Count; i++)
        {
            if (draws[i] is SceneSprite sprite && sprite.Picture == picture)
            {
                return i;
            }
        }

        return -1;
    }
}
