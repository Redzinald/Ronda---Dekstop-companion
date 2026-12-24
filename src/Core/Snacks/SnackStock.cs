using Core.Interfaces;
using Core.Pet;

namespace Core.Snacks;

public class SnackStock(IPetMemoryStore store)
{
    public event Action? Changed;

    public int Count { get; private set; } = Math.Max(0, store.Load().Snacks);

    public bool IsEmpty => Count == 0;

    public void Add(int snacks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(snacks);
        ChangeTo(Count + snacks);
    }

    public void TakeOne()
    {
        if (!IsEmpty)
        {
            ChangeTo(Count - 1);
        }
    }

    private void ChangeTo(int count)
    {
        Count = count;
        _ = store.Change(memory => memory with { Snacks = count });
        Changed?.Invoke();
    }
}
