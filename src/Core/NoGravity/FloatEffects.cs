using Core.Chance;

namespace Core.NoGravity;

public class FloatEffects(Random random)
{
    private const double SpeedPerSpeck = 45;
    private const double FewestSpecks = 2;
    private const double MostSpecks = 9;
    private const double OffTheWall = 3;
    private const double Spread = 10;
    private const double AwayMin = 5;
    private const double AwayMax = 30;
    private const double AlongTheWall = 50;
    private const double BigSpeckChance = 0.4;
    private const double LastsMin = 0.35;
    private const double LastsMax = 0.8;
    private const double SlowsDown = 2;

    private List<DustSpeck> _dust = [];

    public event Action<FloatSound>? Sounded;

    public IReadOnlyList<DustSpeck> Dust => _dust;

    public void Play(string sound, double loudness, double pitch = 1)
    {
        Sounded?.Invoke(new FloatSound(sound, loudness, pitch));
    }

    public void Puff(FloatingBody body, Wall wall, BodyEdges edges, double speed)
    {
        (double touchX, double touchY) = edges.TouchPointOn(wall);
        double x = wall.X == 0 ? body.X + touchX : wall.X < 0 ? 0 : body.Room.Width;
        double y = wall.Y == 0 ? body.Y + touchY : wall.Y < 0 ? 0 : body.Room.Height;
        double specks = Math.Clamp(speed / SpeedPerSpeck, FewestSpecks, MostSpecks);
        List<DustSpeck> dust = [.. _dust];
        for (int i = 0; i < specks; i++)
        {
            double along = random.Between(-1, 1);
            dust.Add(new DustSpeck(
                x - (wall.X * OffTheWall) + (wall.Y * along * Spread),
                y - (wall.Y * OffTheWall) + (wall.X * along * Spread),
                (-wall.X * random.Between(AwayMin, AwayMax)) + (wall.Y * along * AlongTheWall),
                (-wall.Y * random.Between(AwayMin, AwayMax)) + (wall.X * along * AlongTheWall),
                random.NextDouble() < BigSpeckChance ? 2 : 1,
                random.Between(LastsMin, LastsMax)));
        }

        _dust = dust;
    }

    public void Step(double seconds)
    {
        if (_dust.Count == 0)
        {
            return;
        }

        double keeps = Math.Exp(-seconds * SlowsDown);
        _dust =
        [
            .. _dust
                .Select(speck => speck with
                {
                    X = speck.X + (speck.SpeedX * seconds),
                    Y = speck.Y + (speck.SpeedY * seconds),
                    SpeedX = speck.SpeedX * keeps,
                    SpeedY = speck.SpeedY * keeps,
                    SecondsLeft = speck.SecondsLeft - seconds,
                })
                .Where(speck => speck.SecondsLeft > 0),
        ];
    }

    public void Clear()
    {
        _dust = [];
    }
}
