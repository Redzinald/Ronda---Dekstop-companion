using Core.Play;

namespace App.Extensions;

public static class ToyTextExtensions
{
    public static string ToText(this Toy toy) => toy switch
    {
        Toy.RedBall => "Red ball",
        Toy.TennisBall => "Tennis ball",
        Toy.Rope => "Rope",
        Toy.Duck => "Squeaky duck",
        _ => throw new ArgumentOutOfRangeException(nameof(toy), toy, null),
    };

    public static string ToPictureFile(this Toy toy) => toy switch
    {
        Toy.RedBall => "ball_red.png",
        Toy.TennisBall => "ball_tennis.png",
        _ => throw new ArgumentOutOfRangeException(nameof(toy), toy, null),
    };

    public static string ToPlayText(this Toy? toy) => toy switch
    {
        null or Toy.RedBall => "Play ball",
        Toy.Rope => "Play rope",
        _ => toy.Value.ToText(),
    };
}
