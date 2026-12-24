using Core.Interfaces;

namespace Core.Pet;

public static class PetMemoryStoreExtensions
{
    public static PetMemory Change(this IPetMemoryStore store, Func<PetMemory, PetMemory> change)
    {
        PetMemory changed = change(store.Load());
        store.Save(changed);
        return changed;
    }
}
