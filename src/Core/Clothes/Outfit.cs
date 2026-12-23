using Core.Pet;

namespace Core.Clothes;

public record Outfit(IReadOnlyList<WornPiece> Pieces)
{
    public static Outfit On(string clip, int frame, Facing facing, IReadOnlyList<ClothesItem> items, ClothesOverlays overlays)
    {
        List<WornPiece> pieces = [];
        foreach (ClothesPart part in ClothesOverlays.DrawOrder)
        {
            ClothesItem? item = items.FirstOrDefault(each => ClothesCatalog.Of(each.Piece).Part == part);
            if (item is not null && overlays.PieceOf(item.Piece, clip, frame, facing == Facing.Right) is { } picture)
            {
                pieces.Add(new WornPiece(item, picture));
            }
        }

        return new Outfit(pieces);
    }

    public bool CatchesMouse(Coordinates cursor, Coordinates dog, DogWindowDimensions window, Facing facing, Func<string, PictureShape> shapeOf)
    {
        FramePixel pixel = FramePixel.Under(cursor, dog, window, facing);
        return Pieces.Any(piece => piece.Covers(pixel, shapeOf(piece.Picture.File)));
    }
}
