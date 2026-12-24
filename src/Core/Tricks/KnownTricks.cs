using Core.Interfaces;
using Core.Pet;

namespace Core.Tricks;

public class KnownTricks(IPetMemoryStore store)
{
    private readonly HashSet<Trick> _tricks = [.. store.Load().Tricks];

    public bool Knows(Trick trick)
    {
        return _tricks.Contains(trick);
    }

    public void Learn(Trick trick)
    {
        if (_tricks.Add(trick))
        {
            _ = store.Change(memory => memory with { Tricks = [.. _tricks] });
        }
    }
}
