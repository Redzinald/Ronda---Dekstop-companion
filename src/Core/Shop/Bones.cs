using Core.Interfaces;

namespace Core.Shop;

public class Bones(IPetMemoryStore store)
{
    public event Action? Changed;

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
        return true;
    }

    private void ChangeTo(int count)
    {
        Count = count;
        store.Save(store.Load() with { Bones = count });
        Changed?.Invoke();
    }
}
