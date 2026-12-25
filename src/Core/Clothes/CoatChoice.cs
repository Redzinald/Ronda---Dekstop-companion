using Core.Interfaces;
using Core.Pet;

namespace Core.Clothes;

public class CoatChoice
{
    private readonly IPetMemoryStore _store;

    public CoatChoice(IPetMemoryStore store, bool hasSilver)
    {
        _store = store;
        CanChoose = hasSilver;
        Coat = hasSilver ? store.Load().Coat : Coat.Blue;
    }

    public event Action? Changed;

    public bool CanChoose { get; }

    public Coat Coat { get; private set; }

    public void Pick(Coat coat)
    {
        if (!CanChoose || coat == Coat)
        {
            return;
        }

        Coat = coat;
        _ = _store.Change(memory => memory with { Coat = coat });
        Changed?.Invoke();
    }
}
