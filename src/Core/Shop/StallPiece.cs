using Core.Clothes;

namespace Core.Shop;

public record StallPiece(StallSpot Spot, ClothesInfo Info)
{
    public bool GoesOverTheBody => Info.Part == ClothesPart.Face || Info.Piece is ClothesPiece.Collar or ClothesPiece.BowTie or ClothesPiece.TuxedoBowTie;
}
