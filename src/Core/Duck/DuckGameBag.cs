namespace Core.Duck;

public class DuckGameBag(Random random)
{
    private readonly Queue<DuckGame> _bag = [];
    private DuckGame? _last;

    public DuckGame Next()
    {
        if (_bag.Count == 0)
        {
            Fill();
        }

        DuckGame game = _bag.Dequeue();
        _last = game;
        return game;
    }

    private void Fill()
    {
        DuckGame[] games = Enum.GetValues<DuckGame>();
        random.Shuffle(games);
        if (games[0] == _last)
        {
            (games[0], games[^1]) = (games[^1], games[0]);
        }

        foreach (DuckGame game in games)
        {
            _bag.Enqueue(game);
        }
    }
}
