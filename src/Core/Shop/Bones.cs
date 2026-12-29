using Core.Interfaces;
using Core.Pet;

namespace Core.Shop;

public class Bones(IPetMemoryStore store)
{
    public event Action? Changed;

    public event Action? Spent;

    public int Count { get; private set; } = Math.Max(0, store.Load().Bones);

    public void Add(int bones)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bones);
        ChangeTo(Count + bones);
    }

    public bool TrySpend(int bones)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bones);
        if (bones > Count)
        {
            return false;
        }

        ChangeTo(Count - bones);
        Spent?.Invoke();
        return true;
    }

    private void ChangeTo(int count)
    {
        Count = count;
        _ = store.Change(memory => memory with { Bones = count });
        Changed?.Invoke();
    }
}
