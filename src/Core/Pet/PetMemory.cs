using Core.Clothes;
using Core.Stats;
using Core.Tricks;

namespace Core.Pet;

public record PetMemory
{
    public DateTimeOffset? LastMealAt { get; init; }

    public DateTimeOffset? HungryAt { get; init; }

    public IReadOnlyList<ClothesItem> Wears { get; init; } = [];

    public IReadOnlyList<ClothesPiece> Bought { get; init; } = [];

    public IReadOnlyList<Trick> Tricks { get; init; } = [];

    public int Bones { get; init; }

    public DateTimeOffset? NextPresentAt { get; init; }

    public MeterMemory? Meters { get; init; }
}
