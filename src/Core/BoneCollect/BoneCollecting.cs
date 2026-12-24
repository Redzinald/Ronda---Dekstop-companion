using Core.Ground;
using Core.Pet;
using Core.Settings;
using Core.Shop;

namespace Core.BoneCollect;

public class BoneCollecting(Bones bones, BoneShow show, RondaSettings settings)
{
    public void Collect(Coordinates bone, SpaceWithoutTaskbar workArea, double scale)
    {
        Collect(bone, workArea, scale, settings.BonesPerTake);
    }

    public void Collect(Coordinates bone, SpaceWithoutTaskbar workArea, double scale, int count)
    {
        bones.Add(count);
        show.Start(bone, workArea, scale);
    }
}
