using Core.BoneFetch;
using Core.Petting;
using Core.Play;
using Core.Tricks;

namespace Core.Stats;

public class CareEffects
{
    public CareEffects(Meters meters, Stroking stroking, Feeding.Feeding feeding, Fetch fetch, BoneTrip boneTrip, Performing performing)
    {
        stroking.Finished += () => meters.Enjoy(Care.Petting);
        feeding.Finished += () => meters.Enjoy(Care.Meal);
        fetch.Caught += () => meters.Enjoy(Care.Catch);
        boneTrip.Taken += () => meters.Enjoy(Care.Bone);
        performing.Finished += () => meters.Enjoy(Care.Trick);
        boneTrip.SetOut += meters.SetOutForABone;
    }
}
