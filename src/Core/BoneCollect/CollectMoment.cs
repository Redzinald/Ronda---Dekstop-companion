using Core.Animation;
using Core.Pet;

namespace Core.BoneCollect;

public record CollectMoment(int Frame, Coordinates Center, double Scale)
{
    public bool HasLanded => Frame >= SpriteFacts.BoneFlyFrames;

    public Coordinates CornerOfFrame(int centerX, int centerY)
    {
        return Center - (new Coordinates(centerX, centerY) * Scale);
    }
}
