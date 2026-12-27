namespace Core.Chance;

public class ShuffledBag<T>(Random random)
    where T : struct, Enum
{
    private readonly Queue<T> _bag = [];
    private T? _last;

    public T Next()
    {
        if (_bag.Count == 0)
        {
            Fill();
        }

        T next = _bag.Dequeue();
        _last = next;
        return next;
    }

    private void Fill()
    {
        T[] all = Enum.GetValues<T>();
        random.Shuffle(all);
        if (_last is { } last && EqualityComparer<T>.Default.Equals(all[0], last))
        {
            (all[0], all[^1]) = (all[^1], all[0]);
        }

        foreach (T each in all)
        {
            _bag.Enqueue(each);
        }
    }
}
