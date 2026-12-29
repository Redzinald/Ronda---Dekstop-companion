namespace Core.Rulebook;

public record BookLook(BookPart Part, int Frame, int Page)
{
    public IReadOnlyList<int> Spreads { get; init; } = [];

    public BookBite? Bite { get; init; }

    public IReadOnlyList<BookScrap> Scraps { get; init; } = [];
}
