namespace Core.Clothes;

public record Costume(CostumeName Name, IReadOnlyList<ClothesItem> Items)
{
    public IEnumerable<ClothesPiece> Pieces => Items.Select(item => item.Piece);
}
