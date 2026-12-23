using App.Controls;

using Core.Clothes;
using Core.Pet;

namespace App.Services;

public class DogDresser(SpriteLoader sprites, ClothesLoader clothes, ClothesOverlays overlays)
{
    public DogLook LookOf(string clip, int frame, Facing facing, IReadOnlyList<ClothesItem> wears)
    {
        Outfit outfit = Outfit.On(clip, frame, facing, wears, overlays);
        return new DogLook(
            sprites.FrameOf(clip, frame),
            outfit,
            [.. outfit.Pieces.Select(piece => new ClothesLayer(clothes.PictureOf(piece.Picture.File, piece.Item), piece.Picture))]);
    }
}
