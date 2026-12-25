using Core.Interfaces;
using Core.Pet;
using Core.Settings;
using Core.Shop;

namespace Core.Play;

public class ToyBox
{
    private readonly IPetMemoryStore _store;
    private readonly Bones _bones;
    private readonly RondaSettings _settings;
    private readonly HashSet<Toy> _bought;

    public ToyBox(IPetMemoryStore store, Bones bones, RondaSettings settings)
    {
        _store = store;
        _bones = bones;
        _settings = settings;
        PetMemory memory = store.Load();
        _bought = memory.ToysBought.ToHashSet();
        Picked = Owns(memory.Toy) ? memory.Toy : FirstOwned;
    }

    public event Action? Changed;

    public Toy? Picked { get; private set; }

    public IReadOnlyList<Toy> Owned => [.. Enum.GetValues<Toy>().Where(Owns)];

    public bool HasNone => _bought.Count == 0;

    public bool CanSwap => Owned.Count > 1;

    private Toy? FirstOwned => Owned is [var first, ..] ? first : null;

    public bool Owns(Toy toy)
    {
        return _bought.Contains(toy);
    }

    public void Next()
    {
        if (!CanSwap || Picked is not { } picked)
        {
            return;
        }

        List<Toy> owned = [.. Owned];
        Toy next = owned[(owned.IndexOf(picked) + 1) % owned.Count];
        Picked = next;
        _ = _store.Change(memory => memory with { Toy = next });
        Changed?.Invoke();
    }

    public void Buy(Toy toy)
    {
        if (!Owns(toy) && _bones.TrySpend(_settings.ToyPrices[toy]))
        {
            _ = _bought.Add(toy);
            Toy inUse = Picked ?? toy;
            Picked = inUse;
            _ = _store.Change(memory => memory with { ToysBought = [.. _bought], Toy = inUse });
            Changed?.Invoke();
        }
    }
}
