using Core.Clothes;
using Core.Play;
using Core.Stats;
using Core.Tricks;

namespace Core.Pet;

public record PetMemory
{
    public DateTimeOffset? LastMealAt { get; init; }

    public DateTimeOffset? HungryAt { get; init; }

    public IReadOnlyList<ClothesItem> Wears { get; init; } = [];

    public IReadOnlyList<ClothesPiece> Bought { get; init; } = [];

    public IReadOnlyList<Toy> ToysBought { get; init; } = [];

    public Toy Toy { get; init; }

    public Coat Coat { get; init; }

    public IReadOnlyList<Trick> Tricks { get; init; } = [];

    public IReadOnlyDictionary<Trick, int> FailedTries { get; init; } = new Dictionary<Trick, int>();

    public int Bones { get; init; }

    public int Snacks { get; init; }

    public double BoneProgress { get; init; }

    public DateOnly? BonesTakenOn { get; init; }

    public int BonesTakenThatDay { get; init; }

    public int PresentsGivenUpToBond { get; init; }

    public DateTimeOffset? DailyParcelAt { get; init; }

    public DateOnly? DailyParcelTakenOn { get; init; }

    public MeterMemory? Meters { get; init; }
}
