using Core.Pet;

namespace Core.Interfaces;

public interface IPetMemoryStore
{
    PetMemory Load();

    void Save(PetMemory memory);

    void SaveUnsaved();
}
