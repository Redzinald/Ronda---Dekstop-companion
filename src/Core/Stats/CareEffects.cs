using Core.BoneFetch;
using Core.Petting;
using Core.Play;
using Core.Snacks;
using Core.Tricks;

namespace Core.Stats;

public class CareEffects
{
    public CareEffects(Meters meters, Stroking stroking, Feeding.Feeding feeding, Fetch fetch, BoneTrip boneTrip, Performing performing, Snacking snacking)
    {
        stroking.Finished += () => meters.Enjoy(Care.Petting);
        feeding.Finished += () => meters.Enjoy(Care.Meal);
        fetch.Caught += () => meters.Enjoy(Care.Catch);
        boneTrip.Taken += () => meters.Enjoy(Care.Bone);
        performing.Finished += trick => meters.Enjoy(Care.Trick, trick);
        performing.Failed += meters.GetTiredFrom;
        snacking.Eaten += meters.EnjoySnack;
        boneTrip.SetOut += meters.SetOutForABone;
    }
}
