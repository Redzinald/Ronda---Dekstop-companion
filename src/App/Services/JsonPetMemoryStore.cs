using Core.Interfaces;
using Core.Pet;

namespace App.Services;

public class JsonPetMemoryStore : IPetMemoryStore
{
    private const string FileName = "pet.json";

    public PetMemory Load()
    {
        return JsonFile.Read<PetMemory>(FileName);
    }

    public void Save(PetMemory memory)
    {
        JsonFile.Write(FileName, memory);
    }
}
