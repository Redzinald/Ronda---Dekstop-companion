using Core.Attention;
using Core.BoneFetch;
using Core.BowlFetch;
using Core.Duck;
using Core.Ground;
using Core.Hiding;
using Core.NoGravity;
using Core.Petting;
using Core.Play;
using Core.Rest;
using Core.Rope;
using Core.Snacks;
using Core.Tricks;
using Core.Wander;
using Core.WindowGrab;

namespace Core.Pet;

public class FrameSteps(Wandering wandering, Feeding.Feeding feeding, Stroking stroking, Performing performing, PawShaking pawShaking, HighFive highFive, WallFlip wallFlip, Kissing kissing, Stumble stumble, Raven raven, TrickSign trickSign, Teaching teaching, Snacking snacking, Resting resting, BallPlay ballPlay, Fetch fetch, ThrowWait throwWait, BallPutAway ballPutAway, DuckTrip duckTrip, RopeTrip ropeTrip, BoneTrip boneTrip, BowlTrip bowlTrip, WindowTrip windowTrip, NoGravityTrip noGravityTrip, Tiredness tiredness, ComingToYou comingToYou, FullscreenHiding hiding)
{
    public Coordinates Step(Coordinates position, SpaceWithoutTaskbar workArea, IReadOnlyCollection<SpaceWithoutTaskbar> everyWorkArea, DogWindowDimensions window)
    {
        List<SpaceWithoutTaskbar> workAreas = hiding.WithoutFullscreen(everyWorkArea);
        Coordinates dog = feeding.Step(position, workArea, window);
        stroking.Step();
        performing.Step();
        dog = wallFlip.Step(dog, workArea, everyWorkArea, window);
        dog = kissing.Step(dog, workArea, window);
        dog = stumble.Step(dog, workArea, window);
        raven.Step(dog, workArea, window);
        trickSign.Step(dog, workArea, window);
        pawShaking.Step(dog, window);
        highFive.Step(dog, window);
        teaching.Step();
        snacking.Step(dog, window);
        resting.Step();
        ballPlay.Step(dog, workArea, window);
        dog = fetch.Step(dog, workArea, workAreas, window);
        throwWait.Step(dog, workArea, workAreas, window);
        ballPutAway.Step();
        dog = duckTrip.Step(dog, workArea, window);
        dog = ropeTrip.Step(dog, workArea, everyWorkArea, window);
        dog = boneTrip.Step(dog, workArea, everyWorkArea, window);
        dog = bowlTrip.Step(dog, workArea, everyWorkArea, window);
        dog = windowTrip.Step(dog, workArea, window);
        noGravityTrip.StartIfDue(dog, workArea, window);
        tiredness.Step();
        dog = wandering.Step(dog, workArea, workAreas, window);
        comingToYou.Step(dog, workArea, window);
        return dog;
    }
}
