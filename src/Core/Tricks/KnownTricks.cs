using Core.Interfaces;
using Core.Pet;

namespace Core.Tricks;

public class KnownTricks(IPetMemoryStore store)
{
    private readonly HashSet<Trick> _tricks = [.. store.Load().Tricks];
    private readonly Dictionary<Trick, int> _failedTries = new(store.Load().FailedTries);

    public bool Knows(Trick trick)
    {
        return _tricks.Contains(trick);
    }

    public int FailedTriesAt(Trick trick)
    {
        return _failedTries.GetValueOrDefault(trick);
    }

    public void Learn(Trick trick)
    {
        if (_tricks.Add(trick))
        {
            _ = _failedTries.Remove(trick);
            _ = store.Change(memory => memory with { Tricks = [.. _tricks], FailedTries = new Dictionary<Trick, int>(_failedTries) });
        }
    }

    public void FailAt(Trick trick)
    {
        _failedTries[trick] = FailedTriesAt(trick) + 1;
        _ = store.Change(memory => memory with { FailedTries = new Dictionary<Trick, int>(_failedTries) });
    }
}
