using Core.Animation;
using Core.Menu;
using Core.Pet;
using Core.Tricks;

namespace Tests.Tricks;

public class PerformingTests
{
    private const int LongerThanAnyTrick = 200;

    [Theory]
    [InlineData(Trick.GivePaw, ClipNames.TrickPaw, 40)]
    [InlineData(Trick.Spin, ClipNames.HappySpin, 33)]
    [InlineData(Trick.RollOver, ClipNames.TrickRoll, 28)]
    public void PlaysTheTrickOnceAndStandsIdleAsItsLastFrameStarts(Trick trick, string clip, int frames)
    {
        TrickScene scene = new(knows: trick);

        scene.Performing.Request(trick);
        scene.Run(LongerThanAnyTrick);

        List<(string Clip, int Frame, PetState State)> played = [.. scene.Frames.Where(each => each.Clip == clip)];
        Assert.Equal(frames, played.Count);
        Assert.All(played.SkipLast(1), each => Assert.Equal(PetState.DoingTrick, each.State));
        Assert.Equal(PetState.Idle, played[^1].State);
        Assert.Equal(1, scene.Finished);
        Assert.True(scene.Player.IsIdling);
    }

    [Fact]
    public void WaitsUntilHeIsIdle()
    {
        TrickScene scene = new(knows: Trick.Spin);
        scene.Pet.Handle(PetEvent.FoodServed);

        scene.Performing.Request(Trick.Spin);
        scene.Run(LongerThanAnyTrick);
        Assert.Empty(scene.Tricks);

        scene.Pet.Handle(PetEvent.PushStarted);
        scene.Pet.Handle(PetEvent.MealDone);
        scene.Run(LongerThanAnyTrick);
        Assert.Equal([ClipNames.HappySpin], scene.Tricks);
    }

    [Fact]
    public void LooksBackFirstWhenHeLooksAtYou()
    {
        TrickScene scene = new(knows: Trick.GivePaw);
        _ = new LookAtYou(scene.Menu, scene.Pet, scene.Player);
        scene.Menu.Open();
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.LookLoop);

        scene.Performing.Request(Trick.GivePaw);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.TrickPaw);

        string before = scene.Frames.Last(each => each.Clip != ClipNames.TrickPaw).Clip;
        Assert.Equal(ClipNames.LookBack, before);
    }

    [Fact]
    public void TakesOneRequestAtATime()
    {
        TrickScene scene = new(knows: [Trick.GivePaw, Trick.Spin, Trick.RollOver]);

        scene.Performing.Request(Trick.GivePaw);
        scene.Performing.Request(Trick.Spin);
        scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.TrickPaw);
        scene.Performing.Request(Trick.RollOver);
        scene.Run(LongerThanAnyTrick);

        Assert.Equal([ClipNames.TrickPaw], scene.Tricks);
    }

    [Fact]
    public void DoesNotDoATrickHeDoesNotKnow()
    {
        TrickScene scene = new(knows: Trick.GivePaw);

        scene.Performing.Request(Trick.RollOver);
        scene.Run(LongerThanAnyTrick);

        Assert.Empty(scene.Tricks);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AGrabCancelsItWithoutCounting(bool started)
    {
        TrickScene scene = new(knows: Trick.RollOver);
        scene.Performing.Request(Trick.RollOver);
        if (started)
        {
            scene.RunUntil(() => scene.Player.CurrentClip == ClipNames.TrickRoll);
        }

        scene.Pet.Handle(PetEvent.DragStarted);
        scene.Pet.Handle(PetEvent.Dropped);
        scene.Pet.Handle(PetEvent.Landed);
        scene.Run(LongerThanAnyTrick);

        Assert.Equal(PetState.Idle, scene.Pet.State);
        Assert.Equal(0, scene.Finished);
        Assert.True(scene.Performing.CanAsk);
    }

    [Fact]
    public void CannotBeAskedWhileHeldOrFalling()
    {
        TrickScene scene = new(knows: Trick.Spin);

        scene.Pet.Handle(PetEvent.DragStarted);
        Assert.False(scene.Performing.CanAsk);

        scene.Pet.Handle(PetEvent.Dropped);
        Assert.False(scene.Performing.CanAsk);
    }
}
