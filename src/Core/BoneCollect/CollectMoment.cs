using Core.Pet;

namespace Core.BoneCollect;

public record CollectMoment(int Frame, Coordinates Center, double Scale)
{
    public Coordinates CornerOfFrame(int centerX, int centerY)
    {
        return Center - (new Coordinates(centerX, centerY) * Scale);
    }
}
