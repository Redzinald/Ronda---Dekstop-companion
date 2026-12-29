namespace Core.Rulebook;

public class BookScraps(Random random)
{
    public const int Colours = 5;

    private const int PerBite = 16;
    private const int Spread = 40;

    private readonly List<BookScrap> _flying = [];

    public IReadOnlyList<BookScrap> Shown { get; private set; } = [];

    public bool AreGone => _flying.Count == 0;

    public void Clear()
    {
        _flying.Clear();
        Shown = [];
    }

    public void Step()
    {
        Shown = [.. _flying.Select(scrap => scrap.Moved())];
        _flying.Clear();
        _flying.AddRange(Shown.Where(scrap => scrap.Age < scrap.GoneAtAge));
    }

    public void TearOff(int stageX, int stageY)
    {
        for (int i = 0; i < PerBite; i++)
        {
            double angle = Between(0, Math.Tau);
            double speed = Between(5, 19);
            _flying.Add(new BookScrap(
                stageX + Between(-Spread, Spread),
                stageY + Between(-Spread, Spread),
                Math.Cos(angle) * speed,
                Math.Sin(angle) * speed,
                Width: 2 * (int)Math.Round(Between(1, 6)),
                Height: 2 * (int)Math.Round(Between(1, 4)),
                Colour: i % Colours,
                Age: 0,
                GoneAtAge: (int)Math.Round(Between(16, 34))));
        }
    }

    private double Between(double from, double to)
    {
        return from + ((to - from) * random.NextDouble());
    }
}
