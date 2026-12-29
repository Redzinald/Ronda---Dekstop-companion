namespace Core.NoGravity;

public class Swim
{
    public bool OnlyTurnsUpright { get; init; }

    public double LastsFor { get; init; }

    public double SpeedY { get; init; }

    public double Time { get; set; }

    public double? EndsAt { get; set; }
}
