namespace Core.Rulebook;

public record BookCommand(BookMove Move, int Page = 0)
{
    public static readonly BookCommand Next = new(BookMove.Next);
    public static readonly BookCommand Previous = new(BookMove.Previous);
    public static readonly BookCommand Close = new(BookMove.Close);

    public static BookCommand GoTo(int page) => new(BookMove.GoTo, page);
}
