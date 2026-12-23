using Core.Clothes;

namespace Core.Pet;

public record PetMemory
{
    public DateTimeOffset? LastMealAt { get; init; }

    public IReadOnlyList<ClothesItem> Wears { get; init; } = [];

    public IReadOnlyList<ClothesPiece> Bought { get; init; } = [];

    public int Bones { get; init; }
}
