using Core.Attention;
using Core.BoneFetch;
using Core.Ground;
using Core.Hiding;
using Core.Petting;
using Core.Play;
using Core.Rest;
using Core.Tricks;
using Core.Wander;

namespace Core.Pet;

public class FrameSteps(Wandering wandering, Feeding.Feeding feeding, Stroking stroking, Performing performing, Teaching teaching, Resting resting, BallPlay ballPlay, Fetch fetch, ThrowWait throwWait, BallPutAway ballPutAway, BoneTrip boneTrip, Tiredness tiredness, ComingToYou comingToYou, FullscreenHiding hiding)
{
    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea, DogWindowDimensions window)
    {
        List<SpaceWithoutTaskbar> workAreas = hiding.WithoutFullscreen(everyWorkArea);
        Coordinates dog = feeding.Step(position, workArea, window);
        stroking.Step();
        performing.Step();
        teaching.Step();
        resting.Step();
        ballPlay.Step(dog, workArea, window);
        dog = fetch.Step(dog, workArea, workAreas, window);
        throwWait.Step(dog, workArea, workAreas, window);
        ballPutAway.Step();
        dog = boneTrip.Step(dog, workArea, everyWorkArea, window);
        tiredness.Step();
        dog = wandering.Step(dog, workArea, workAreas, window);
        comingToYou.Step(dog, workArea, window);
        return dog;
    }
}
