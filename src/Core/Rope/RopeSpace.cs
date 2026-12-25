using Core.Animation;
using Core.Pet;

namespace Core.Rope;

/// <summary>Sprite pixels on the screen: X from the screen's left, Y as a row of his frame while he stands.</summary>
public record RopeSpace(int StandingTop, double Scale)
{
    public SpritePoint ToSprite(Coordinates screen) => new(screen.X / Scale, (screen.Y - StandingTop) / Scale);

    public Coordinates ToScreen(SpritePoint point) => new((int)Math.Round(point.X * Scale), StandingTop + (int)Math.Round(point.Y * Scale));
}
