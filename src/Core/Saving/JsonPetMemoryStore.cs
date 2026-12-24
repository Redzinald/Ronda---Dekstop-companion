using Core.Interfaces;
using Core.Pet;
using Core.Settings;

namespace Core.Saving;

public class JsonPetMemoryStore(SaveFolder folder, RondaSettings settings) : SavedFile<PetMemory>(folder, "pet.json", settings), IPetMemoryStore;
