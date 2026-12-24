using Core.BoneCollect;
using Core.Clothes;
using Core.ClothesCollect;
using Core.Ground;
using Core.Pet;
using Core.Settings;

namespace Core.Presents;

public class PresentOpening(PresentSchedule schedule, Wardrobe wardrobe, ClothesShow clothesShow, BoneCollecting boneCollecting, RondaSettings settings, Random random)
{
    public void Open(Coordinates parcel, SpaceWithoutTaskbar workArea, double scale)
    {
        if (schedule.Take() == PresentKind.Bones)
        {
            int bones = random.Next(settings.DailyParcelBonesMin, settings.DailyParcelBonesMax + 1);
            boneCollecting.Collect(parcel, workArea, scale, bones);
            return;
        }

        IReadOnlyList<ClothesPiece> missing = wardrobe.MissingFrom(ClothesCatalog.Pieces.Select(info => info.Piece));
        if (missing.Count == 0)
        {
            boneCollecting.Collect(parcel, workArea, scale, settings.PresentBones);
            return;
        }

        ClothesPiece piece = missing[random.Next(missing.Count)];
        wardrobe.Receive(piece);
        clothesShow.Add([new ClothesItem(piece, wardrobe.ColourOf(piece))], parcel, workArea, scale);
    }
}
