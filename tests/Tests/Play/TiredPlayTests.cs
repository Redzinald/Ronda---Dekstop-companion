using Core.Animation;
using Core.Pet;

namespace Tests.Play;

public class TiredPlayTests
{
    private const int AFewSeconds = 60;

    [Theory]
    [InlineData(19.9, false)]
    [InlineData(20, true)]
    public void ThrowsTheBallOnlyFromTwentyEnergy(double energy, bool throws)
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Meters.SetForDebugging(energy, mood: 100);

        scene.Play.Request();
        scene.Frames(1);

        Assert.Equal(throws, scene.Ball.IsOut);
    }

    [Fact]
    public void WillNotPlayWhileHungry()
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Hunger.SetLastMeal(scene.Time.GetUtcNow() - TimeSpan.FromHours(8));

        scene.Play.Request();
        scene.Frames(1);
        Assert.False(scene.Ball.IsOut);

        scene.Ball.Throw(new Coordinates(1200, 600), Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);
        scene.Frames(AFewSeconds);
        Assert.Equal(PetState.Idle, scene.Pet.State);
    }

    [Fact]
    public void ForgetsAnAskedThrowInsteadOfKeepingItForLater()
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Meters.SetForDebugging(energy: 10, mood: 100);
        scene.Play.Request();
        scene.Frames(1);

        scene.Meters.SetForDebugging(energy: 100, mood: 100);
        scene.Frames(AFewSeconds);

        Assert.False(scene.Ball.IsOut);
    }

    [Fact]
    public void IgnoresABallYouHoldOrThrowWhileTired()
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Meters.SetForDebugging(energy: 19, mood: 100);
        scene.Ball.Throw(new Coordinates(1200, 600), Facing.Right, FetchScene.WorkArea, FetchScene.Window.Scale);
        scene.Ball.Grab(scene.Ball.Center);
        scene.Frames(AFewSeconds);
        Assert.Equal(PetState.Idle, scene.Pet.State);

        scene.Ball.Release();
        scene.Frames(AFewSeconds);

        Assert.Equal(PetState.Idle, scene.Pet.State);
        Assert.False(scene.Fetch.WantsBall);
    }

    [Fact]
    public void FinishesAFetchHeStartedBeforeHeGotTired()
    {
        FetchScene scene = new(ClipNames.CatchLow);
        scene.Play.Request();
        scene.FramesUntil(() => scene.Pet.State == PetState.Fetching);

        scene.Meters.SetForDebugging(energy: 10, mood: 100);

        scene.FramesUntil(() => scene.Ball.IsWithRonda);
        scene.FramesUntil(() => scene.Pet.State == PetState.Idle);
    }
}
