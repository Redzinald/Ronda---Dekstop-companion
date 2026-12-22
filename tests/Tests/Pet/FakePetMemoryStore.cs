using Core.Interfaces;
using Core.Pet;

namespace Tests.Pet;

public class FakePetMemoryStore(PetMemory? saved = null) : IPetMemoryStore
{
    public PetMemory Saved { get; private set; } = saved ?? new PetMemory();

    public PetMemory Load()
    {
        return Saved;
    }

    public void Save(PetMemory memory)
    {
        Saved = memory;
    }
}
