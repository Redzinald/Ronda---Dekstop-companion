using Core.Pet;

namespace Core.Clothes;

public record WornPiece(ClothesItem Item, ClothesOverlayPiece Picture)
{
    public bool Covers(FramePixel pixel, PictureShape shape)
    {
        int x = pixel.Column - Picture.X;
        int y = pixel.Row - Picture.Y;
        return x >= 0 && y >= 0 && x < Picture.Width && y < Picture.Height && shape.IsSolidAt(Picture.SourceX + x, Picture.SourceY + y);
    }
}
